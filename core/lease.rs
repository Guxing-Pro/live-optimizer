use std::ffi::c_void;
use std::slice;
type Handle = *mut c_void;
const NORMAL: u32 = 0x20;
const ABOVE: u32 = 0x8000;
const BELOW: u32 = 0x4000;
#[link(name = "kernel32")]
extern "system" {
    fn GetPriorityClass(h: Handle) -> u32;
    fn SetPriorityClass(h: Handle, value: u32) -> i32;
    fn GetProcessDefaultCpuSets(h: Handle, list: *mut u32, n: u32, count: *mut u32) -> i32;
    fn SetProcessDefaultCpuSets(h: Handle, list: *const u32, n: u32) -> i32;
    fn GetProcessAffinityMask(h: Handle, allowed: *mut usize, all: *mut usize) -> i32;
}
fn priority(original: u32, web: bool, boost: bool) -> u32 {
    if original != NORMAL {
        original
    } else if web {
        BELOW
    } else if boost {
        ABOVE
    } else {
        NORMAL
    }
}
unsafe fn unrestricted(h: Handle) -> bool {
    let (mut a, mut b) = (0usize, 0usize);
    GetProcessAffinityMask(h, &mut a, &mut b) != 0 && a == b && b != 0
}
unsafe fn sets(h: Handle) -> Option<Vec<u32>> {
    let mut items = [0u32; 64];
    let mut len = 0;
    if GetProcessDefaultCpuSets(h, items.as_mut_ptr(), 64, &mut len) == 0 || len > 64 {
        return None;
    }
    let mut ids = items[..len as usize].to_vec();
    ids.sort_unstable();
    Some(ids)
}
pub struct Lease {
    initial: u32,
    last: u32,
    allow: bool,
    web: bool,
    ours: Vec<u32>,
}
impl Lease {
    unsafe fn apply(&mut self, h: Handle, desired: &[u32], boost: bool, release: bool) -> i32 {
        let wanted = if release {
            self.initial
        } else {
            priority(self.initial, self.web, boost)
        };
        let current = GetPriorityClass(h);
        let mut status = 1;
        if current == 0 {
            status = 0
        } else if wanted != self.last && current == self.last {
            if SetPriorityClass(h, wanted) != 0 {
                self.last = wanted
            } else {
                status = 0
            }
        }
        if !self.allow || (desired.is_empty() && self.ours.is_empty()) {
            return status;
        }
        let desired = if release || !unrestricted(h) {
            &[][..]
        } else {
            desired
        };
        if desired == self.ours.as_slice() {
            return status;
        }
        let Some(before) = sets(h) else { return 0 };
        if self.ours != before {
            self.allow = false;
            return status;
        }
        let ids = if desired.is_empty() {
            std::ptr::null()
        } else {
            desired.as_ptr()
        };
        if SetProcessDefaultCpuSets(h, ids, desired.len() as u32) == 0 {
            return 0;
        }
        self.ours = desired.to_vec();
        if sets(h).as_deref() != Some(desired) {
            return 0;
        }
        status
    }
}
#[no_mangle]
pub unsafe extern "C" fn live_open(h: Handle, web: i32, enable: i32) -> *mut Lease {
    let priority = GetPriorityClass(h);
    if priority == 0 {
        return std::ptr::null_mut();
    }
    let allow = enable != 0 && unrestricted(h) && sets(h).is_some_and(|x| x.is_empty());
    Box::into_raw(Box::new(Lease {
        initial: priority,
        last: priority,
        allow,
        web: web != 0,
        ours: Vec::new(),
    }))
}
#[no_mangle]
pub unsafe extern "C" fn live_apply(
    l: *mut Lease,
    h: Handle,
    sets: *const u32,
    n: i32,
    boost: i32,
) -> i32 {
    if l.is_null() || !(0..=64).contains(&n) || (n != 0 && sets.is_null()) {
        return 0;
    }
    let ids = if n == 0 {
        &[]
    } else {
        slice::from_raw_parts(sets, n as usize)
    };
    (*l).apply(h, ids, boost != 0, false)
}
#[no_mangle]
pub unsafe extern "C" fn live_restore(l: *mut Lease, h: Handle) -> i32 {
    if l.is_null() {
        return 1;
    }
    (*l).apply(h, &[], false, true)
}
#[no_mangle]
pub unsafe extern "C" fn live_close(l: *mut Lease) {
    if !l.is_null() {
        drop(Box::from_raw(l))
    }
}

#[test]
fn respect_custom_priorities() {
    assert_eq!(priority(0x40, true, true), 0x40);
    assert_eq!(priority(NORMAL, true, true), BELOW);
    assert_eq!(priority(NORMAL, false, true), ABOVE);
    assert_eq!(priority(NORMAL, false, false), NORMAL);
}

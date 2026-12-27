//! Cheap negative check for the hidden tray. A match always goes through
//! the desktop worker's full session, identity and role checks.
use std::ffi::c_void;
use std::mem::{size_of, zeroed};

type Handle = *mut c_void;
const PROCESSES: u32 = 2;
const NO_MORE_FILES: u32 = 18;

#[repr(C)]
struct Entry {
    size: u32,
    usage: u32,
    pid: u32,
    heap: usize,
    module: u32,
    threads: u32,
    parent: u32,
    priority: i32,
    flags: u32,
    name: [u16; 260],
}

#[link(name = "kernel32")]
extern "system" {
    fn CreateToolhelp32Snapshot(flags: u32, pid: u32) -> Handle;
    fn Process32FirstW(snapshot: Handle, entry: *mut Entry) -> i32;
    fn Process32NextW(snapshot: Handle, entry: *mut Entry) -> i32;
    fn GetLastError() -> u32;
    fn CloseHandle(handle: Handle) -> i32;
}

fn matches(name: &[u16], expected: &[u8]) -> bool {
    name.get(expected.len()) == Some(&0)
        && name.iter().zip(expected).all(|(&c, &b)| c <= 127 && (c as u8).eq_ignore_ascii_case(&b))
}

fn trigger(name: &[u16], solo: bool) -> bool {
    matches(name, b"kwailive.exe")
        || (solo && (matches(name, b"obs64.exe") || matches(name, b"obs32.exe")))
}

#[no_mangle]
pub extern "C" fn live_idle(solo: i32) -> i32 {
    unsafe {
        let snapshot = CreateToolhelp32Snapshot(PROCESSES, 0);
        if snapshot as isize == -1 {
            return 0;
        }
        let mut entry: Entry = zeroed();
        entry.size = size_of::<Entry>() as u32;
        let mut ok = Process32FirstW(snapshot, &mut entry);
        let idle = loop {
            if ok == 0 {
                break GetLastError() == NO_MORE_FILES;
            }
            if trigger(&entry.name, solo != 0) {
                break false;
            }
            ok = Process32NextW(snapshot, &mut entry);
        };
        CloseHandle(snapshot);
        i32::from(idle)
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn only_expected_triggers() {
        let wide = |s: &str| s.encode_utf16().chain([0]).collect::<Vec<_>>();
        assert!(trigger(&wide("KwaiLive.exe"), false));
        assert!(trigger(&wide("OBS64.exe"), true));
        assert!(trigger(&wide("obs32.exe"), true));
        assert!(!trigger(&wide("OBS64.exe"), false));
        assert!(!trigger(&wide("kwailive.exe.bak"), true));
        assert!(!trigger(&wide("wallpaper64.exe"), true));
        assert_eq!(size_of::<Entry>(), if cfg!(target_pointer_width = "64") { 568 } else { 556 });
    }
}

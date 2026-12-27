use std::slice;
// roles: 1 main, 2 GPU, 3 node, 4 renderer, 5 OBS, 6 audio, 7 network, 8 crash, 9 other.
fn classify(s: &str) -> i32 {
    if s.trim().is_empty() {
        return 0;
    }
    let kind = s
        .split_ascii_whitespace()
        .find_map(|t| t.strip_prefix("--type="));
    match kind {
        None => 1,
        Some("gpu-process") => 2,
        Some("renderer") => 4,
        Some("crashpad-handler") => 8,
        Some("utility") if s.contains("node.mojom.NodeService") => 3,
        Some("utility") if s.contains("audio.mojom.AudioService") => 6,
        Some("utility") if s.contains("network.mojom.NetworkService") => 7,
        _ => 9,
    }
}
#[no_mangle]
pub unsafe extern "C" fn live_role(s: *const u16, len: i32) -> i32 {
    if s.is_null() || !(1..=32768).contains(&len) {
        return 0;
    }
    classify(&String::from_utf16_lossy(slice::from_raw_parts(
        s,
        len as usize,
    )))
}
#[no_mangle]
pub extern "C" fn live_select(role: i32, flags: i32) -> i32 {
    let kw = flags & 1 != 0;
    let obs = flags & 2 != 0;
    let standalone = flags & 4 != 0;
    let main = kw || obs && standalone;
    if !main {
        return 0;
    }
    match role {
        1 if kw => 1,
        2 if kw && flags & 8 != 0 => 1,
        3 if kw && flags & 16 != 0 => 1,
        4 if kw && flags & 32 != 0 => 1,
        5 if obs && (flags & 64 != 0 || !kw && standalone) => 1,
        _ => 0,
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn selection() {
        assert_eq!(classify("kwailive.exe --type=renderer"), 4);
        assert_eq!(
            classify("kwailive.exe --type=utility --utility-sub-type=node.mojom.NodeService"),
            3
        );
        for f in 0..128 {
            for role in [0, 6, 7, 8, 9] {
                assert_eq!(live_select(role, f), 0)
            }
        }
        assert_eq!(live_select(5, 6), 1);
        assert_eq!(live_select(5, 2), 0);

        assert_eq!(live_select(4, 33), 1);
        assert_eq!(live_select(4, 32), 0);
    }
}

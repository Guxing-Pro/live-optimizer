//! 直播优化助手 Windows scheduling core. The desktop worker owns all handles.
mod idle;
mod lease;
mod planner;
mod pressure;
mod roles;
#[no_mangle]
pub extern "C" fn live_abi() -> u32 {
    0x2062
}

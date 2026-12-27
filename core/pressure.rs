//! Two busy samples enter relief. Three quiet samples leave it.
//! The worker supplies one sample per time window, per live session.
const IDLE: u32 = 0;
const RISING: u32 = 1;
const RELIEF: u32 = 2;
const COOLING: u32 = 3;
const RECOVERING: u32 = 4;

#[no_mangle]
pub extern "C" fn live_pressure(state: u32, system: f64, web: f64) -> u32 {
    let active = (RELIEF..=RECOVERING).contains(&state);
    if system >= 70.0 || web >= 6.0 {
        if state == RISING || active {
            RELIEF
        } else {
            RISING
        }
    } else if system >= 0.0 && system < 55.0 && web >= 0.0 && web < 3.0 {
        match state {
            RELIEF => COOLING,
            COOLING => RECOVERING,
            _ => IDLE,
        }
    } else if active {
        RELIEF
    } else {
        IDLE
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn thresholds() {
        assert_eq!(live_pressure(IDLE, 70., 0.), RISING);
        assert_eq!(live_pressure(RISING, 20., 6.), RELIEF);
        assert_eq!(live_pressure(RISING, 69., 5.9), IDLE);
        assert_eq!(live_pressure(COOLING, 55., 1.), RELIEF);
        assert_eq!(live_pressure(RECOVERING, 54., 3.), RELIEF);
        assert_eq!(live_pressure(RECOVERING, 54., 2.9), IDLE);
        assert_eq!(live_pressure(COOLING, -1., 0.), RELIEF);
    }
}

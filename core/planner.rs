use std::slice;
#[derive(Default)]
pub struct Plan {
    load: Vec<f64>,
    last: Option<f64>,
    pools: [u64; 3],
    hot: bool,
    mode: i32,
    hybrid: bool,
}
fn best(n: usize, count: usize, score: impl Fn(usize) -> f64) -> u64 {
    let mut order: Vec<_> = (0..n).collect();
    order.sort_by(|&a, &b| score(a).total_cmp(&score(b)));
    order
        .iter()
        .take(count)
        .fold(0u64, |mask, &id| mask | (1u64 << id))
}
fn has(pool: u64, i: usize) -> f64 {
    ((pool >> i) & 1) as f64
}
impl Plan {
    fn sample(&mut self, v: &[f64], tier: &[i32], time: f64, mode: i32, hybrid: bool) -> i32 {
        let n = v.len();
        if !(5..=64).contains(&n)
            || tier.len() != n
            || !time.is_finite()
            || v.iter()
                .any(|x| !x.is_finite() || !(0.0..=100.0).contains(x))
        {
            *self = Plan::default();
            return -1;
        }
        if self.load.len() != n || self.mode != mode || self.hybrid != hybrid {
            *self = Plan {
                mode,
                hybrid,
                load: v.to_vec(),
                ..Default::default()
            };
        } else {
            for (avg, &x) in self.load.iter_mut().zip(v) {
                *avg = 0.68 * (*avg) + 0.32 * x;
            }
        }
        let avg = self.load.iter().sum::<f64>() / n as f64;
        if v.iter().sum::<f64>() >= 92.0 * n as f64 || avg >= 80.0 || (self.hot && avg > 70.0) {
            self.hot = true;
            self.pools = [0; 3];
            self.last = Some(time);
            return 2;
        }
        let cooldown = if mode == 2 { 36.0 } else { 24.0 };
        if self.last.is_some_and(|t| time >= t && time - t < cooldown) {
            return if self.hot { 2 } else { 1 };
        }
        let max = *tier.iter().max().unwrap() as f64;
        let min = *tier.iter().min().unwrap() as f64;
        let perf = |i: usize| {
            if !hybrid || max <= min {
                0.0
            } else {
                (tier[i] as f64 - min) / (max - min)
            }
        };
        let (main, web) = match mode {
            1 => (90, 22),
            2 => (70, 30),
            _ => (80, 27),
        };
        let take = (n * main + 99) / 100;
        let a = best(n, take, |i| {
            self.load[i] - 20.0 * perf(i) - 10.0 * has(self.pools[0], i)
        });
        let b = best(n, take, |i| {
            self.load[i] - 17.0 * perf(i) + 13.0 * has(a, i) - 10.0 * has(self.pools[1], i)
        });
        let c = best(n, ((n * web + 99) / 100).max(2), |i| {
            self.load[i] + 15.0 * perf(i) + 13.0 * has(a, i) + 8.0 * has(b, i)
                - 10.0 * has(self.pools[2], i)
        });
        self.pools = [a, b, c];
        self.hot = false;
        self.last = Some(time);
        1
    }
}
#[no_mangle]
pub extern "C" fn live_plan() -> *mut Plan {
    Box::into_raw(Box::default())
}
#[no_mangle]
pub unsafe extern "C" fn live_drop(p: *mut Plan) {
    if !p.is_null() {
        drop(Box::from_raw(p))
    }
}
#[no_mangle]
pub unsafe extern "C" fn live_tick(
    p: *mut Plan,
    v: *const f64,
    t: *const i32,
    n: i32,
    time: f64,
    mode: i32,
    hybrid: i32,
    out: *mut u64,
    filtered: *mut f64,
) -> i32 {
    if p.is_null()
        || v.is_null()
        || t.is_null()
        || out.is_null()
        || filtered.is_null()
        || !(1..=64).contains(&n)
    {
        return -1;
    }
    let p = &mut *p;
    let n = n as usize;
    let result = p.sample(
        slice::from_raw_parts(v, n),
        slice::from_raw_parts(t, n),
        time,
        mode,
        hybrid != 0,
    );
    if result > 0 {
        out.copy_from_nonoverlapping(p.pools.as_ptr(), 3);
        filtered.copy_from_nonoverlapping(p.load.as_ptr(), n);
    }
    result
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn layouts_and_hysteresis() {
        for n in 1..=65 {
            for mode in 0..3 {
                for hybrid in [true, false] {
                    let tiers: Vec<_> = (0..n).map(|i| i32::from(i < n / 2)).collect();
                    let mut p = Plan::default();
                    let mut loads: Vec<_> = (0..n).map(|i| 75.0 * i as f64 / n as f64).collect();
                    let r = p.sample(&loads, &tiers, 0., mode, hybrid);
                    if !(5..=64).contains(&n) {
                        assert_eq!(r, -1);
                        continue;
                    }
                    assert_eq!(r, 1);
                    let old = p.pools;
                    assert!(old[2].count_ones() >= 2);
                    assert!(old[0].count_ones() as usize <= n);
                    loads.reverse();
                    for i in 1..6 {
                        p.sample(&loads, &tiers, 4. * i as f64, mode, hybrid);
                    }
                    assert_eq!(p.pools, old);
                    p.sample(&loads, &tiers, 40., mode, hybrid);
                    assert_ne!(p.pools[2], old[2]);
                    assert_eq!(p.sample(&vec![99.; n], &tiers, 41., mode, hybrid), 2);
                    assert_eq!(p.pools, [0; 3]);
                    for i in 0..20 {
                        p.sample(&vec![12.; n], &tiers, 45. + i as f64 * 4., mode, hybrid);
                    }
                    assert!(!p.hot);
                }
            }
        }
    }

    #[test]
    fn invalid_samples_release_pools() {
        let mut p = Plan::default();
        for value in [f64::NAN, -1.0, 101.0] {
            assert_eq!(p.sample(&[10.; 8], &[0; 8], 0., 0, false), 1);
            assert_eq!(p.sample(&[value; 8], &[0; 8], 4., 0, false), -1);
            assert_eq!(p.pools, [0; 3]);
        }
    }
}

/// Sudarshana Chakra cubic Bezier arc + dot-product clamped homing steering.
pub fn cubic_bezier(
    p0: (f32, f32),
    p1: (f32, f32),
    p2: (f32, f32),
    p3: (f32, f32),
    t: f32,
) -> (f32, f32) {
    let t = t.clamp(0.0, 1.0);
    let u = 1.0 - t;
    let uu = u * u;
    let uuu = uu * u;
    let tt = t * t;
    let ttt = tt * t;
    let x = uuu * p0.0 + 3.0 * uu * t * p1.0 + 3.0 * u * tt * p2.0 + ttt * p3.0;
    let y = uuu * p0.1 + 3.0 * uu * t * p1.1 + 3.0 * u * tt * p2.1 + ttt * p3.1;
    (x, y)
}

/// Rotates velocity vector `vel` toward `to_target` using clamped angular speed derived
/// from cos(theta) = (v · d) / (||v|| ||d||).
pub fn steer_homing(vel: (f32, f32), to_target: (f32, f32), max_turn_rate_rad: f32, dt: f32) -> (f32, f32) {
    let v_len = vel.0.hypot(vel.1);
    let d_len = to_target.0.hypot(to_target.1);
    if v_len <= 1e-6 || d_len <= 1e-6 {
        return vel;
    }

    let vx = vel.0 / v_len;
    let vy = vel.1 / v_len;
    let dx = to_target.0 / d_len;
    let dy = to_target.1 / d_len;

    let cos_theta = (vx * dx + vy * dy).clamp(-1.0, 1.0);
    let angle = cos_theta.acos();
    let cross = vx * dy - vy * dx;
    let sign = if cross >= 0.0 { 1.0 } else { -1.0 };

    let max_step = max_turn_rate_rad * dt;
    let turn = angle.min(max_step) * sign;
    let (s, c) = turn.sin_cos();

    let rx = vx * c - vy * s;
    let ry = vx * s + vy * c;
    (rx * v_len, ry * v_len)
}

/// Airavata's Ghanta radial shockwave: R(t) = c_sound * t.
/// Returns true if enemy at (ex, ey) is reached by the expanding ring.
pub fn ghanta_hits_target(
    origin_x: f32,
    origin_y: f32,
    enemy_x: f32,
    enemy_y: f32,
    elapsed_t: f32,
    c_sound: f32,
) -> bool {
    let r = (c_sound * elapsed_t).max(0.0);
    let dist_sq = (enemy_x - origin_x).powi(2) + (enemy_y - origin_y).powi(2);
    dist_sq <= r * r
}

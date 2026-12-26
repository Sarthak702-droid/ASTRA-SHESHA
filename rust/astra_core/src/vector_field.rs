/// Vayavyastra radial/curl wind force field F_wind(x, y).
#[derive(Clone, Copy, Debug)]
pub struct WindField {
    pub center_x: f32,
    pub center_y: f32,
    pub radius: f32,
    pub radial_strength: f32,
    pub curl_strength: f32,
}

impl WindField {
    pub fn new(center_x: f32, center_y: f32, radius: f32, radial_strength: f32, curl_strength: f32) -> Self {
        Self {
            center_x,
            center_y,
            radius,
            radial_strength,
            curl_strength,
        }
    }

    /// Computes wind force (fx, fy) at position (x, y).
    pub fn force_at(&self, x: f32, y: f32) -> (f32, f32) {
        let dx = x - self.center_x;
        let dy = y - self.center_y;
        let dist_sq = dx * dx + dy * dy;
        if dist_sq <= 1e-6 || dist_sq > self.radius * self.radius {
            return (0.0, 0.0);
        }
        let dist = dist_sq.sqrt();
        let falloff = 1.0 - (dist / self.radius);
        let nx = dx / dist;
        let ny = dy / dist;

        // Radial push + perpendicular curl swirl (-ny, nx)
        let fx = (nx * self.radial_strength - ny * self.curl_strength) * falloff;
        let fy = (ny * self.radial_strength + nx * self.curl_strength) * falloff;
        (fx, fy)
    }
}

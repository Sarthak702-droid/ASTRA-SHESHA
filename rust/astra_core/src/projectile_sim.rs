use crate::spatial_hash::SpatialHashGrid;
use crate::vector_field::WindField;

/// Data-Oriented Structure of Arrays (SoA) projectile simulation.
/// Handles 10,000+ Narayanastra arrows with Semi-Implicit Euler integration:
///   v(t+dt) = v(t) + a * dt
///   p(t+dt) = p(t) + v(t+dt) * dt
/// And exponential surrender damping:
///   v(t) = v_0 * exp(-lambda * t)
pub struct ProjectileSim {
    pub pos_x: Vec<f32>,
    pub pos_y: Vec<f32>,
    pub vel_x: Vec<f32>,
    pub vel_y: Vec<f32>,
    pub acc_x: Vec<f32>,
    pub acc_y: Vec<f32>,
    pub age: Vec<f32>,
    pub max_age: Vec<f32>,
    pub active: Vec<bool>,
    pub grid: SpatialHashGrid,
}

impl ProjectileSim {
    pub fn with_capacity(capacity: usize, cell_size: f32) -> Self {
        Self {
            pos_x: Vec::with_capacity(capacity),
            pos_y: Vec::with_capacity(capacity),
            vel_x: Vec::with_capacity(capacity),
            vel_y: Vec::with_capacity(capacity),
            acc_x: Vec::with_capacity(capacity),
            acc_y: Vec::with_capacity(capacity),
            age: Vec::with_capacity(capacity),
            max_age: Vec::with_capacity(capacity),
            active: Vec::with_capacity(capacity),
            grid: SpatialHashGrid::new(cell_size),
        }
    }

    pub fn spawn(&mut self, px: f32, py: f32, vx: f32, vy: f32, ax: f32, ay: f32, max_age: f32) -> usize {
        let id = self.pos_x.len();
        self.pos_x.push(px);
        self.pos_y.push(py);
        self.vel_x.push(vx);
        self.vel_y.push(vy);
        self.acc_x.push(ax);
        self.acc_y.push(ay);
        self.age.push(0.0);
        self.max_age.push(max_age);
        self.active.push(true);
        id
    }

    pub fn active_count(&self) -> usize {
        self.active.iter().filter(|&&a| a).count()
    }

    pub fn clear(&mut self) {
        self.pos_x.clear();
        self.pos_y.clear();
        self.vel_x.clear();
        self.vel_y.clear();
        self.acc_x.clear();
        self.acc_y.clear();
        self.age.clear();
        self.max_age.clear();
        self.active.clear();
        self.grid.clear();
    }

    /// Steps all active projectiles using Semi-Implicit Euler integration,
    /// optional Vayavyastra wind fields, and optional Narayanastra surrender damping.
    pub fn step(&mut self, dt: f32, wind: Option<&WindField>, surrender_damping_lambda: Option<f32>) {
        self.grid.clear();
        let damp = surrender_damping_lambda.map(|l| (-l * dt).exp());

        for i in 0..self.active.len() {
            if !self.active[i] {
                continue;
            }
            self.age[i] += dt;
            if self.age[i] >= self.max_age[i] {
                self.active[i] = false;
                continue;
            }

            let (wfx, wfy) = wind
                .map(|w| w.force_at(self.pos_x[i], self.pos_y[i]))
                .unwrap_or((0.0, 0.0));

            // Semi-Implicit Euler: update velocity first, then position with new velocity.
            self.vel_x[i] += (self.acc_x[i] + wfx) * dt;
            self.vel_y[i] += (self.acc_y[i] + wfy) * dt;

            if let Some(factor) = damp {
                self.vel_x[i] *= factor;
                self.vel_y[i] *= factor;
                if self.vel_x[i].hypot(self.vel_y[i]) < 0.05 {
                    self.active[i] = false;
                    continue;
                }
            }

            self.pos_x[i] += self.vel_x[i] * dt;
            self.pos_y[i] += self.vel_y[i] * dt;

            self.grid.insert(i, self.pos_x[i], self.pos_y[i]);
        }
    }

    /// Counts and deactivates projectiles colliding with a circle (player/shield).
    pub fn resolve_hits(&mut self, cx: f32, cy: f32, radius: f32) -> usize {
        let mut candidates = Vec::new();
        self.grid.query_radius(cx, cy, radius, &mut candidates);
        let r_sq = radius * radius;
        let mut hits = 0;

        for idx in candidates {
            if !self.active[idx] {
                continue;
            }
            let dx = self.pos_x[idx] - cx;
            let dy = self.pos_y[idx] - cy;
            if dx * dx + dy * dy <= r_sq {
                self.active[idx] = false;
                hits += 1;
            }
        }
        hits
    }
}

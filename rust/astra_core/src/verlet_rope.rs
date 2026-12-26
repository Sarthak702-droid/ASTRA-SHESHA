/// Varuna's Pasha Verlet rope physics.
/// Chain of point masses constrained to fixed segment lengths ||p_{i+1} - p_i|| = L0.
#[derive(Clone, Copy, Debug)]
pub struct RopeNode {
    pub x: f32,
    pub y: f32,
    pub old_x: f32,
    pub old_y: f32,
    pub pinned: bool,
}

pub struct VerletRope {
    pub nodes: Vec<RopeNode>,
    pub segment_length: f32,
}

impl VerletRope {
    pub fn new(count: usize, start_x: f32, start_y: f32, segment_length: f32) -> Self {
        let mut nodes = Vec::with_capacity(count);
        for i in 0..count {
            let x = start_x + (i as f32) * segment_length;
            nodes.push(RopeNode {
                x,
                y: start_y,
                old_x: x,
                old_y: start_y,
                pinned: i == 0,
            });
        }
        Self { nodes, segment_length }
    }

    pub fn set_pin(&mut self, index: usize, x: f32, y: f32, pinned: bool) {
        if let Some(n) = self.nodes.get_mut(index) {
            n.x = x;
            n.y = y;
            n.old_x = x;
            n.old_y = y;
            n.pinned = pinned;
        }
    }

    pub fn step(&mut self, dt: f32, gravity_y: f32, constraint_iters: usize) {
        let dt_sq = dt * dt;
        for n in &mut self.nodes {
            if n.pinned {
                continue;
            }
            let vx = (n.x - n.old_x) * 0.99;
            let vy = (n.y - n.old_y) * 0.99;
            n.old_x = n.x;
            n.old_y = n.y;
            n.x += vx;
            n.y += vy + gravity_y * dt_sq;
        }

        for _ in 0..constraint_iters {
            for i in 0..self.nodes.len().saturating_sub(1) {
                let (a_x, a_y, a_pin) = (self.nodes[i].x, self.nodes[i].y, self.nodes[i].pinned);
                let (b_x, b_y, b_pin) = (self.nodes[i + 1].x, self.nodes[i + 1].y, self.nodes[i + 1].pinned);

                let dx = b_x - a_x;
                let dy = b_y - a_y;
                let dist = dx.hypot(dy).max(1e-6);
                let diff = (dist - self.segment_length) / dist;

                if !a_pin && !b_pin {
                    self.nodes[i].x += dx * 0.5 * diff;
                    self.nodes[i].y += dy * 0.5 * diff;
                    self.nodes[i + 1].x -= dx * 0.5 * diff;
                    self.nodes[i + 1].y -= dy * 0.5 * diff;
                } else if !a_pin {
                    self.nodes[i].x += dx * diff;
                    self.nodes[i].y += dy * diff;
                } else if !b_pin {
                    self.nodes[i + 1].x -= dx * diff;
                    self.nodes[i + 1].y -= dy * diff;
                }
            }
        }
    }
}

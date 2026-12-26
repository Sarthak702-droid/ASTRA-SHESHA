pub mod cellular_automata;
pub mod chakra_homing;
pub mod projectile_sim;
pub mod spatial_hash;
pub mod vector_field;
pub mod verlet_rope;

pub use cellular_automata::{ElementCell, ElementalGrid};
pub use chakra_homing::{cubic_bezier, ghanta_hits_target, steer_homing};
pub use projectile_sim::ProjectileSim;
pub use spatial_hash::SpatialHashGrid;
pub use vector_field::WindField;
pub use verlet_rope::{RopeNode, VerletRope};

/// Exponential Narayanastra damage scaling: D(r) = D0 * 2^r
pub fn narayanastra_damage(base_damage: f64, resistance: u32) -> f64 {
    base_damage * 2f64.powi(resistance.min(30) as i32)
}

/// World Stability drop when two Mahastras collide: ΔS = -k * (P1 * P2)
pub fn mahastra_stability_delta(k: f64, p1: f64, p2: f64) -> f64 {
    -k * (p1 * p2)
}

#[cfg(feature = "godot-ext")]
mod gdext_bridge {
    use super::*;
    use godot::prelude::*;

    struct AstraCoreExtension;

    #[gdextension]
    unsafe impl ExtensionLibrary for AstraCoreExtension {}

    #[derive(GodotClass)]
    #[class(base=Node)]
    pub struct AstraPhysicsBridge {
        sim: ProjectileSim,
        base: Base<Node>,
    }

    #[godot_api]
    impl INode for AstraPhysicsBridge {
        fn init(base: Base<Node>) -> Self {
            Self {
                sim: ProjectileSim::with_capacity(10_240, 2.0),
                base,
            }
        }
    }

    #[godot_api]
    impl AstraPhysicsBridge {
        #[func]
        pub fn spawn_arrow(&mut self, px: f32, py: f32, vx: f32, vy: f32, max_age: f32) -> i64 {
            self.sim.spawn(px, py, vx, vy, 0.0, 0.0, max_age) as i64
        }

        #[func]
        pub fn step_arrows(&mut self, dt: f32, surrender_lambda: f32) {
            let damp = if surrender_lambda > 0.0 {
                Some(surrender_lambda)
            } else {
                None
            };
            self.sim.step(dt, None, damp);
        }

        #[func]
        pub fn active_arrow_count(&self) -> i64 {
            self.sim.active_count() as i64
        }

        #[func]
        pub fn resolve_hits(&mut self, cx: f32, cy: f32, radius: f32) -> i64 {
            self.sim.resolve_hits(cx, cy, radius) as i64
        }

        #[func]
        pub fn clear_arrows(&mut self) {
            self.sim.clear();
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn ten_thousand_arrows_step_and_spatial_hash_collision() {
        let mut sim = ProjectileSim::with_capacity(10_500, 2.0);
        for i in 0..10_000 {
            let x = (i % 100) as f32 * 0.5;
            let y = (i / 100) as f32 * 0.5;
            sim.spawn(x, y, 5.0, 0.0, 0.0, 0.0, 10.0);
        }
        assert_eq!(sim.active_count(), 10_000);

        sim.step(1.0 / 60.0, None, None);
        assert_eq!(sim.active_count(), 10_000);

        let hits = sim.resolve_hits(10.0, 10.0, 1.5);
        assert!(hits > 0, "Spatial hash collision should detect nearby arrows");
        assert_eq!(sim.active_count(), 10_000 - hits);
    }

    #[test]
    fn surrender_damping_decays_velocity_exponentially() {
        let mut sim = ProjectileSim::with_capacity(1, 2.0);
        sim.spawn(0.0, 0.0, 100.0, 0.0, 0.0, 0.0, 10.0);
        for _ in 0..60 {
            sim.step(1.0 / 60.0, None, Some(4.0));
        }
        assert!(sim.vel_x[0] < 3.0, "Expected velocity decay, got {}", sim.vel_x[0]);
    }

    #[test]
    fn vayavyastra_wind_field_deflects_arrows() {
        let wind = WindField::new(0.0, 0.0, 20.0, 10.0, 5.0);
        let (fx, fy) = wind.force_at(5.0, 0.0);
        assert!(fx > 0.0 && fy > 0.0);
    }

    #[test]
    fn cellular_automata_fire_and_water_create_steam() {
        let mut grid = ElementalGrid::new(6, 6);
        grid.add_fire(2, 2, 1.0);
        grid.add_water(2, 2, 1.0);
        grid.step(0.15, 0.05);
        let cell = grid.get(2, 2);
        assert!(cell.steam > 0.5, "Expected steam reaction, got {}", cell.steam);
        assert!(cell.fire < 0.2 && cell.water < 0.2);
    }

    #[test]
    fn verlet_rope_preserves_segment_length() {
        let mut rope = VerletRope::new(6, 0.0, 0.0, 1.0);
        rope.step(1.0 / 60.0, -9.8, 12);
        for i in 0..rope.nodes.len() - 1 {
            let dx = rope.nodes[i + 1].x - rope.nodes[i].x;
            let dy = rope.nodes[i + 1].y - rope.nodes[i].y;
            let len = dx.hypot(dy);
            assert!((len - 1.0).abs() < 0.05, "Segment {i} length drifted to {len}");
        }
    }

    #[test]
    fn chakra_bezier_homing_and_ghanta_shockwave() {
        let mid = cubic_bezier((0.0, 0.0), (0.0, 10.0), (10.0, 10.0), (10.0, 0.0), 0.5);
        assert!((mid.0 - 5.0).abs() < 1e-4 && mid.1 > 5.0);

        let steered = steer_homing((10.0, 0.0), (0.0, 10.0), 2.0, 0.25);
        assert!(steered.1 > 0.0, "Chakra should steer upward toward target");

        assert!(!ghanta_hits_target(0.0, 0.0, 10.0, 0.0, 0.2, 20.0));
        assert!(ghanta_hits_target(0.0, 0.0, 10.0, 0.0, 0.6, 20.0));
    }

    #[test]
    fn narayanastra_and_stability_formulas() {
        assert_eq!(narayanastra_damage(10.0, 0), 10.0);
        assert_eq!(narayanastra_damage(10.0, 3), 80.0);
        assert!((mahastra_stability_delta(0.005, 80.0, 95.0) - (-38.0)).abs() < 1e-6);
    }
}

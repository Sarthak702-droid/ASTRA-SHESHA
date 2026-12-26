use std::collections::HashMap;

/// 2D Spatial Hash Grid bucketing entities by floor(pos / cell_size)
/// for near-O(N) collision checks across 10,000+ Narayanastra arrows.
pub struct SpatialHashGrid {
    cell_size: f32,
    inv_cell_size: f32,
    buckets: HashMap<(i32, i32), Vec<usize>>,
}

impl SpatialHashGrid {
    pub fn new(cell_size: f32) -> Self {
        assert!(cell_size > 0.0, "cell_size must be positive");
        Self {
            cell_size,
            inv_cell_size: 1.0 / cell_size,
            buckets: HashMap::new(),
        }
    }

    pub fn cell_size(&self) -> f32 {
        self.cell_size
    }

    #[inline]
    pub fn cell_coords(&self, x: f32, y: f32) -> (i32, i32) {
        (
            (x * self.inv_cell_size).floor() as i32,
            (y * self.inv_cell_size).floor() as i32,
        )
    }

    pub fn clear(&mut self) {
        for list in self.buckets.values_mut() {
            list.clear();
        }
    }

    pub fn insert(&mut self, id: usize, x: f32, y: f32) {
        let key = self.cell_coords(x, y);
        self.buckets.entry(key).or_default().push(id);
    }

    pub fn query_radius(&self, cx: f32, cy: f32, radius: f32, out: &mut Vec<usize>) {
        out.clear();
        let min_cx = ((cx - radius) * self.inv_cell_size).floor() as i32;
        let max_cx = ((cx + radius) * self.inv_cell_size).floor() as i32;
        let min_cy = ((cy - radius) * self.inv_cell_size).floor() as i32;
        let max_cy = ((cy + radius) * self.inv_cell_size).floor() as i32;

        for gx in min_cx..=max_cx {
            for gy in min_cy..=max_cy {
                if let Some(indices) = self.buckets.get(&(gx, gy)) {
                    out.extend_from_slice(indices);
                }
            }
        }
    }
}

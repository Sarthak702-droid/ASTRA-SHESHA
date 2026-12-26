/// 2D Cellular Automata grid for Agneyastra (fire) vs Varunastra (water) clashes.
/// Overlapping fire and water cancel each other out and produce steam (blinds boss LoS).
#[derive(Clone, Copy, Debug, Default)]
pub struct ElementCell {
    pub fire: f32,
    pub water: f32,
    pub steam: f32,
}

pub struct ElementalGrid {
    pub width: usize,
    pub height: usize,
    cells: Vec<ElementCell>,
    scratch: Vec<ElementCell>,
}

impl ElementalGrid {
    pub fn new(width: usize, height: usize) -> Self {
        let len = width * height;
        Self {
            width,
            height,
            cells: vec![ElementCell::default(); len],
            scratch: vec![ElementCell::default(); len],
        }
    }

    #[inline]
    fn idx(&self, x: usize, y: usize) -> usize {
        y * self.width + x
    }

    pub fn get(&self, x: usize, y: usize) -> ElementCell {
        self.cells[self.idx(x, y)]
    }

    pub fn add_fire(&mut self, x: usize, y: usize, amount: f32) {
        if x < self.width && y < self.height {
            let i = self.idx(x, y);
            self.cells[i].fire = (self.cells[i].fire + amount).clamp(0.0, 1.0);
        }
    }

    pub fn add_water(&mut self, x: usize, y: usize, amount: f32) {
        if x < self.width && y < self.height {
            let i = self.idx(x, y);
            self.cells[i].water = (self.cells[i].water + amount).clamp(0.0, 1.0);
        }
    }

    pub fn step(&mut self, diffusion: f32, steam_decay: f32) {
        let w = self.width;
        let h = self.height;

        for y in 0..h {
            for x in 0..w {
                let center_idx = self.idx(x, y);
                let mut f_sum = self.cells[center_idx].fire;
                let mut w_sum = self.cells[center_idx].water;
                let mut s_sum = self.cells[center_idx].steam;
                let mut n = 0.0;
                let mut nf = 0.0;
                let mut nw = 0.0;

                for (dx, dy) in [(-1isize, 0), (1, 0), (0, -1), (0, 1)] {
                    let nx = x as isize + dx;
                    let ny = y as isize + dy;
                    if nx >= 0 && nx < w as isize && ny >= 0 && ny < h as isize {
                        let c = self.cells[self.idx(nx as usize, ny as usize)];
                        nf += c.fire;
                        nw += c.water;
                        n += 1.0;
                    }
                }

                if n > 0.0 {
                    f_sum = f_sum * (1.0 - diffusion) + (nf / n) * diffusion;
                    w_sum = w_sum * (1.0 - diffusion) + (nw / n) * diffusion;
                }

                // Reaction: fire + water cancel out -> steam!
                let react = f_sum.min(w_sum);
                f_sum = (f_sum - react).clamp(0.0, 1.0);
                w_sum = (w_sum - react).clamp(0.0, 1.0);
                s_sum = (s_sum * (1.0 - steam_decay) + react * 1.5).clamp(0.0, 1.0);

                self.scratch[center_idx] = ElementCell {
                    fire: f_sum,
                    water: w_sum,
                    steam: s_sum,
                };
            }
        }
        std::mem::swap(&mut self.cells, &mut self.scratch);
    }

    pub fn total_steam(&self) -> f32 {
        self.cells.iter().map(|c| c.steam).sum()
    }
}

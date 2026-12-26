import fs from "node:fs";
import path from "node:path";
import { Client } from "/home/sarthaktripathy/.local/share/mcp-servers/game-asset-mcp/node_modules/@gradio/client/dist/index.js";

const SPACE = process.env.HF_SPACE || "tencent/Hunyuan3D-2.1";
const ENDPOINT = process.env.HF_ENDPOINT || "/generation_all";
const IN_FILE = process.argv[2];
const OUT_FILE = process.argv[3];

if (!IN_FILE || !OUT_FILE) {
  console.error("Usage: node hf_image_to_3d.mjs <input.png> <output.glb>");
  process.exit(1);
}

console.log(`[hf3d] Connecting to ${SPACE} ...`);
const client = await Client.connect(
  SPACE,
  process.env.HF_TOKEN ? { hf_token: process.env.HF_TOKEN } : {}
);
const mime = IN_FILE.toLowerCase().endsWith(".png") ? "image/png" : "image/jpeg";
const blob = new Blob([fs.readFileSync(IN_FILE)], { type: mime });

async function runPredict(endpoint) {
  console.log(`[hf3d] Uploading ${IN_FILE} -> ${endpoint} ...`);
  const payload = {
    image: blob,
    mv_image_front: null,
    mv_image_back: null,
    mv_image_left: null,
    mv_image_right: null,
    steps: Number(process.env.HF_STEPS || 30),
    guidance_scale: Number(process.env.HF_GUIDANCE || 5.5),
    seed: Number(process.env.HF_SEED || 1234),
    octree_resolution: Number(process.env.HF_OCTREE || 256),
    check_box_rembg: process.env.HF_REMBG === "1",
    num_chunks: 8000,
    randomize_seed: false,
  };
  if (SPACE === "tencent/Hunyuan3D-2") {
    payload.caption = null;
  }
  return await client.predict(endpoint, payload);
}

let res;
try {
  res = await runPredict(ENDPOINT);
} catch (err) {
  console.warn(`[hf3d] ${ENDPOINT} failed:`, err?.message || err);
  if (ENDPOINT === "/generation_all" && process.env.NO_SHAPE_FALLBACK !== "1") {
    console.warn("[hf3d] Falling back to /shape_generation ...");
    res = await runPredict("/shape_generation");
  } else {
    throw err;
  }
}

function findUrl(obj) {
  if (!obj || typeof obj !== "object") return null;
  if (typeof obj.url === "string" && obj.url.startsWith("http")) return obj.url;
  if (obj.value && typeof obj.value.url === "string") return obj.value.url;
  if (Array.isArray(obj)) {
    for (const el of obj) {
      const u = findUrl(el);
      if (u) return u;
    }
  } else {
    for (const v of Object.values(obj)) {
      const u = findUrl(v);
      if (u) return u;
    }
  }
  return null;
}

const fileUrl = findUrl(res.data);
if (!fileUrl) {
  console.error("[hf3d] No GLB URL returned:", JSON.stringify(res.data).slice(0, 800));
  process.exit(2);
}

console.log(`[hf3d] Downloading ${fileUrl} -> ${OUT_FILE}`);
const dl = await fetch(fileUrl);
if (!dl.ok) throw new Error(`HTTP ${dl.status} downloading ${fileUrl}`);
fs.mkdirSync(path.dirname(OUT_FILE), { recursive: true });
fs.writeFileSync(OUT_FILE, Buffer.from(await dl.arrayBuffer()));
console.log(`[hf3d] Saved ${OUT_FILE} (${fs.statSync(OUT_FILE).size} bytes)`);
process.exit(0);

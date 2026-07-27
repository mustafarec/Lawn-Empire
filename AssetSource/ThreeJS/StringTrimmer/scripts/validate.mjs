import { readFileSync, statSync } from "node:fs";
import { resolve } from "node:path";

const root = resolve(import.meta.dirname, "..");
const requiredFiles = [
  "src/createStringTrimmer.ts",
  "src/materials.ts",
  "src/reviewScene.ts",
  "index.html",
  "package.json",
  "README.md",
  "unity_translation.json",
  "unity_translation.md",
  "hierarchy.json",
  "dimensions.json",
  "materials.json",
  "collider_spec.md",
  "lod_recommendations.md",
  "quality_report.md",
];
const screenshots = [
  "front-three-quarter.png",
  "rear-three-quarter.png",
  "side.png",
  "top.png",
  "gameplay-isometric.png",
];

for (const file of requiredFiles) statSync(resolve(root, file));

const translation = JSON.parse(
  readFileSync(resolve(root, "unity_translation.json"), "utf8"),
);
const hierarchy = JSON.parse(readFileSync(resolve(root, "hierarchy.json"), "utf8"));
const materials = JSON.parse(readFileSync(resolve(root, "materials.json"), "utf8"));

function flatten(node) {
  return [node.name, ...(node.children ?? []).flatMap(flatten)];
}

const translatedNames = translation.components.map(({ name }) => name);
const hierarchyNames = flatten(hierarchy.root);
if (new Set(translatedNames).size !== translatedNames.length) {
  throw new Error("Duplicate translation component name");
}
if (translatedNames.length !== 21) {
  throw new Error(`Expected 21 named components, found ${translatedNames.length}`);
}
if (translatedNames.slice().sort().join("|") !== hierarchyNames.slice().sort().join("|")) {
  throw new Error("Hierarchy and Unity translation component names differ");
}
if (materials.materials.length !== 6) {
  throw new Error(`Expected 6 shared materials, found ${materials.materials.length}`);
}

for (const screenshot of screenshots) {
  const bytes = readFileSync(resolve(root, "screenshots", screenshot));
  if (bytes.length < 10_000 || bytes.toString("hex", 0, 8) !== "89504e470d0a1a0a") {
    throw new Error(`${screenshot} is not a non-empty PNG`);
  }
  const width = bytes.readUInt32BE(16);
  const height = bytes.readUInt32BE(20);
  if (width !== 1080 || height !== 1920) {
    throw new Error(`${screenshot} is ${width}x${height}, expected 1080x1920`);
  }
}

console.log("String Trimmer source, specifications, hierarchy and screenshots validated.");


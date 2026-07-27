import { readFileSync, statSync } from "node:fs";
import { resolve } from "node:path";

const root = resolve(import.meta.dirname, "..");
const requiredFiles = [
  "src/createPressureWasher.ts", "src/createSprayGun.ts", "src/materials.ts", "src/reviewScene.ts", "index.html", "package.json", "README.md",
  "unity_translation.json", "unity_translation.md", "hierarchy.json", "dimensions.json", "materials.json", "collider_spec.md", "lod_recommendations.md", "hose_implementation.md", "quality_report.md",
];
const screenshots = ["front-three-quarter.png", "rear-three-quarter.png", "side.png", "front.png", "top.png", "gameplay-isometric.png", "spray-gun-close-up.png"];
for (const file of requiredFiles) statSync(resolve(root, file));

const translation = JSON.parse(readFileSync(resolve(root, "unity_translation.json"), "utf8"));
const hierarchy = JSON.parse(readFileSync(resolve(root, "hierarchy.json"), "utf8"));
const materials = JSON.parse(readFileSync(resolve(root, "materials.json"), "utf8"));
const source = readFileSync(resolve(root, "src/createPressureWasher.ts"), "utf8") + readFileSync(resolve(root, "src/createSprayGun.ts"), "utf8");
const reviewSource = readFileSync(resolve(root, "src/reviewScene.ts"), "utf8") + readFileSync(resolve(root, "index.html"), "utf8");
function flatten(node) { return [node.name, ...(node.children ?? []).flatMap(flatten)]; }
const translationNames = translation.components.map(({ component }) => component);
const hierarchyNames = flatten(hierarchy.root);
if (new Set(translationNames).size !== translationNames.length) throw new Error("Duplicate translation component name");
if (translationNames.slice().sort().join("|") !== hierarchyNames.slice().sort().join("|")) throw new Error("Hierarchy and translation names differ");
if (translationNames.length < 45) throw new Error(`Expected detailed hierarchy, found ${translationNames.length} components`);
if (materials.materials.length !== 8) throw new Error(`Expected 8 materials, found ${materials.materials.length}`);
for (const name of translationNames) if (!source.includes(`"${name}"`)) throw new Error(`Source does not define ${name}`);
for (const component of translation.components) {
  for (const property of ["parent", "geometry", "dimensions", "localPosition", "localRotation", "localScale", "material", "pivotPurpose", "animationPurpose", "socketPurpose", "unityGeometry", "collider", "shadow", "lod"]) {
    if (!(property in component)) throw new Error(`${component.component} lacks ${property}`);
  }
}
for (const control of ["front-three-quarter", "rear-three-quarter", "side", "front", "top", "gameplay-isometric", "spray-gun-close-up", "turntable", "wireframe", "toggle-body", "toggle-hose", "toggle-gun", "toggle-wand", "toggle-proxy"]) {
  if (!reviewSource.includes(control)) throw new Error(`Review control missing: ${control}`);
}
for (const screenshot of screenshots) {
  const bytes = readFileSync(resolve(root, "screenshots", screenshot));
  if (bytes.length < 10_000 || bytes.toString("hex", 0, 8) !== "89504e470d0a1a0a") throw new Error(`${screenshot} is not a non-empty PNG`);
  if (bytes.readUInt32BE(16) !== 1080 || bytes.readUInt32BE(20) !== 1920) throw new Error(`${screenshot} is not 1080x1920`);
}
console.log("Pressure Washer source, specifications, hierarchy and screenshots validated.");

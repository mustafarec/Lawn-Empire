import {
  ACESFilmicToneMapping,
  AmbientLight,
  Color,
  DirectionalLight,
  GridHelper,
  MathUtils,
  Mesh,
  MeshStandardMaterial,
  PerspectiveCamera,
  PlaneGeometry,
  Scene,
  SRGBColorSpace,
  Vector3,
  WebGLRenderer,
} from "three";
import { OrbitControls } from "three/examples/jsm/controls/OrbitControls.js";
import { createStringTrimmer } from "./createStringTrimmer";
import { setMaterialWireframe } from "./materials";

const app = document.querySelector<HTMLDivElement>("#app");
if (!app) throw new Error("Missing #app");

const scene = new Scene();
scene.background = new Color("#dfe3e2");
const renderer = new WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.outputColorSpace = SRGBColorSpace;
renderer.toneMapping = ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.05;
renderer.shadowMap.enabled = true;
app.append(renderer.domElement);

const camera = new PerspectiveCamera(34, window.innerWidth / window.innerHeight, 0.01, 50);
const controls = new OrbitControls(camera, renderer.domElement);
controls.enableDamping = true;
controls.dampingFactor = 0.07;
controls.minDistance = 1.25;
controls.maxDistance = 8;
controls.target.set(0, 0.56, -0.61);

const { root, materials } = createStringTrimmer();
scene.add(root);

const ground = new Mesh(
  new PlaneGeometry(8, 8),
  new MeshStandardMaterial({ color: "#c8cdca", roughness: 0.93 }),
);
ground.name = "ReviewGroundPlane";
ground.rotation.x = -Math.PI / 2;
ground.position.y = -0.006;
ground.receiveShadow = true;
scene.add(ground);

const grid = new GridHelper(4, 20, "#aeb4b1", "#bdc2bf");
grid.name = "ReviewScaleGrid";
grid.position.y = -0.004;
scene.add(grid);

scene.add(new AmbientLight("#e9f0f2", 0.48));
const key = new DirectionalLight("#fff4e6", 4.2);
key.name = "StudioKeyLight";
key.position.set(2.8, 4.2, 2.2);
key.castShadow = true;
key.shadow.mapSize.set(2048, 2048);
key.shadow.camera.left = -2;
key.shadow.camera.right = 2;
key.shadow.camera.top = 2;
key.shadow.camera.bottom = -2;
scene.add(key);
const fill = new DirectionalLight("#dcecff", 2.1);
fill.name = "StudioFillLight";
fill.position.set(-3, 2, 2);
scene.add(fill);
const rim = new DirectionalLight("#fff0d5", 2.8);
rim.name = "StudioRimLight";
rim.position.set(1.5, 3, -3);
scene.add(rim);

const target = new Vector3(0, 0.56, -0.61);
const presets = {
  "front-three-quarter": new Vector3(2.3, 1.65, 2.8),
  "rear-three-quarter": new Vector3(-4, 2.3, -4.3),
  side: new Vector3(5.8, 0.85, -0.62),
  top: new Vector3(0.04, 3.9, -0.6),
  "gameplay-isometric": new Vector3(2.15, 2.5, 2.46),
} as const;
type Preset = keyof typeof presets;

function setPreset(name: Preset) {
  camera.up.set(0, name === "top" ? 0 : 1, name === "top" ? -1 : 0);
  camera.position.copy(presets[name]);
  controls.target.copy(target);
  camera.lookAt(target);
  controls.update();
  document.querySelectorAll<HTMLButtonElement>("[data-preset]").forEach((button) => {
    button.classList.toggle("active", button.dataset.preset === name);
  });
}

function buildHierarchy() {
  const list = document.querySelector<HTMLDivElement>("#hierarchy-list");
  if (!list) return;
  const rows: string[] = [];
  root.traverse((object) => {
    if (!object.userData.component) return;
    let depth = 0;
    let parent = object.parent;
    while (parent && parent !== root.parent) {
      depth += 1;
      parent = parent.parent;
    }
    rows.push(`<div class="tree-row" style="--depth:${depth}">${object.name}</div>`);
  });
  list.innerHTML = rows.join("");
}

let turntable = false;
document.querySelectorAll<HTMLButtonElement>("[data-preset]").forEach((button) => {
  button.addEventListener("click", () => setPreset(button.dataset.preset as Preset));
});
document.querySelector<HTMLButtonElement>("#turntable")?.addEventListener("click", (event) => {
  turntable = !turntable;
  (event.currentTarget as HTMLButtonElement).classList.toggle("active", turntable);
});
document.querySelector<HTMLButtonElement>("#wireframe")?.addEventListener("click", (event) => {
  const enabled = !(event.currentTarget as HTMLButtonElement).classList.contains("active");
  setMaterialWireframe(materials, enabled);
  (event.currentTarget as HTMLButtonElement).classList.toggle("active", enabled);
});

const parameters = new URLSearchParams(location.search);
const screenshotPreset = parameters.get("screenshot") as Preset | null;
const requestedPreset = screenshotPreset ?? (parameters.get("preset") as Preset | null);
setPreset(requestedPreset && requestedPreset in presets ? requestedPreset : "gameplay-isometric");
buildHierarchy();
if (screenshotPreset || parameters.get("capture") === "1") {
  document.body.classList.add("capture");
}

let previous = performance.now();
function animate(now: number) {
  requestAnimationFrame(animate);
  const delta = Math.min((now - previous) / 1000, 0.05);
  previous = now;
  if (turntable) root.rotation.y += delta * MathUtils.degToRad(18);
  controls.update();
  renderer.render(scene, camera);
}
requestAnimationFrame(animate);

window.addEventListener("resize", () => {
  camera.aspect = window.innerWidth / window.innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

Object.assign(window, {
  reviewApi: {
    setPreset,
    componentNames: [] as string[],
    boundsMeters: {} as Record<string, number>,
  },
});
const reviewApi = (window as typeof window & {
  reviewApi: { componentNames: string[]; boundsMeters: Record<string, number> };
}).reviewApi;
root.traverse((object) => {
  if (object.userData.component) reviewApi.componentNames.push(object.name);
});
reviewApi.boundsMeters = { totalLength: 1.69, cuttingWidth: 0.38, shaftDiameter: 0.04 };

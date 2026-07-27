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
import { createPressureWasher } from "./createPressureWasher";
import { setMaterialWireframe } from "./materials";

const app = document.querySelector<HTMLDivElement>("#app");
if (!app) throw new Error("Missing #app");

const scene = new Scene();
scene.background = new Color("#dce2e0");
const renderer = new WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.outputColorSpace = SRGBColorSpace;
renderer.toneMapping = ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.05;
renderer.shadowMap.enabled = true;
app.append(renderer.domElement);

const camera = new PerspectiveCamera(33, window.innerWidth / window.innerHeight, 0.01, 50);
const controls = new OrbitControls(camera, renderer.domElement);
controls.enableDamping = true;
controls.dampingFactor = 0.07;
controls.minDistance = 0.65;
controls.maxDistance = 6;

const { root, materials } = createPressureWasher();
scene.add(root);
const ground = new Mesh(new PlaneGeometry(8, 8), new MeshStandardMaterial({ color: "#c9ceca", roughness: 0.94 }));
ground.name = "ReviewGroundPlane";
ground.rotation.x = -Math.PI / 2;
ground.position.y = -0.006;
ground.receiveShadow = true;
scene.add(ground);
const grid = new GridHelper(4, 20, "#aab2af", "#bcc2be");
grid.name = "ReviewScaleGrid";
grid.position.y = -0.004;
scene.add(grid);

scene.add(new AmbientLight("#eaf1f1", 0.48));
const key = new DirectionalLight("#fff1df", 4.1);
key.name = "StudioKeyLight";
key.position.set(2.8, 4.2, 3.2);
key.castShadow = true;
key.shadow.mapSize.set(2048, 2048);
key.shadow.camera.left = -2;
key.shadow.camera.right = 2;
key.shadow.camera.top = 2;
key.shadow.camera.bottom = -2;
scene.add(key);
const fill = new DirectionalLight("#dbeeff", 2.05);
fill.name = "StudioFillLight";
fill.position.set(-3, 2.2, 2);
scene.add(fill);
const rim = new DirectionalLight("#fff1dc", 2.7);
rim.name = "StudioRimLight";
rim.position.set(-2, 3.1, -3);
scene.add(rim);

const target = new Vector3(0, 0.43, 0.02);
const presets = {
  "front-three-quarter": new Vector3(1.72, 1.28, 2.05),
  "rear-three-quarter": new Vector3(-1.9, 1.34, -2.1),
  side: new Vector3(2.55, 0.82, -0.04),
  front: new Vector3(0, 0.88, 2.62),
  top: new Vector3(0.1, 3.5, 0.35),
  "gameplay-isometric": new Vector3(1.72, 2.1, 2.1),
  "spray-gun-close-up": new Vector3(0.42, 0.76, 2.05),
} as const;
type Preset = keyof typeof presets;

function setPreset(name: Preset) {
  const closeUp = name === "spray-gun-close-up";
  const presetTarget = closeUp ? new Vector3(0.255, 0.45, 0.08) : name === "top" ? new Vector3(0.1, 0.43, 0.35) : target;
  camera.up.set(0, name === "top" ? 0 : 1, name === "top" ? -1 : 0);
  camera.position.copy(presets[name]);
  controls.target.copy(presetTarget);
  camera.lookAt(presetTarget);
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

function bindVisibility(id: string, componentName: string) {
  document.querySelector<HTMLButtonElement>(`#${id}`)?.addEventListener("click", (event) => {
    const targetObject = root.getObjectByName(componentName);
    if (!targetObject) return;
    targetObject.visible = !targetObject.visible;
    (event.currentTarget as HTMLButtonElement).classList.toggle("active", !targetObject.visible);
  });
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
bindVisibility("toggle-body", "ChassisAssembly");
bindVisibility("toggle-hose", "HoseAssembly");
bindVisibility("toggle-gun", "SprayGun");
bindVisibility("toggle-wand", "SprayWand");
bindVisibility("toggle-proxy", "CollisionProxy");

const parameters = new URLSearchParams(location.search);
const screenshotPreset = parameters.get("screenshot") as Preset | null;
const requestedPreset = screenshotPreset ?? (parameters.get("preset") as Preset | null);
setPreset(requestedPreset && requestedPreset in presets ? requestedPreset : "gameplay-isometric");
buildHierarchy();
if (screenshotPreset || parameters.get("capture") === "1") document.body.classList.add("capture");
if (screenshotPreset === "spray-gun-close-up") {
  ["ChassisAssembly", "PumpAssembly", "HoseAssembly", "CableStorageAssembly"].forEach((name) => {
    const component = root.getObjectByName(name);
    if (component) component.visible = false;
  });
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
    boundsMeters: { bodyHeight: 0.88, bodyWidth: 0.42, bodyDepth: 0.37, wandLength: 0.7 },
  },
});
const reviewApi = (window as typeof window & { reviewApi: { componentNames: string[] } }).reviewApi;
root.traverse((object) => {
  if (object.userData.component) reviewApi.componentNames.push(object.name);
});

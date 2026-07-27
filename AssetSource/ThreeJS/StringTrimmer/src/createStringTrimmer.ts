import {
  BoxGeometry,
  CapsuleGeometry,
  CatmullRomCurve3,
  CylinderGeometry,
  ExtrudeGeometry,
  Group,
  MathUtils,
  Mesh,
  Object3D,
  Quaternion,
  Shape,
  SphereGeometry,
  TorusGeometry,
  TubeGeometry,
  Vector3,
  type BufferGeometry,
  type Material,
} from "three";
import {
  createStringTrimmerMaterials,
  type StringTrimmerMaterials,
} from "./materials";

export interface StringTrimmerAsset {
  root: Group;
  materials: StringTrimmerMaterials;
}

const Y_AXIS = new Vector3(0, 1, 0);

function component<T extends Object3D>(object: T, name: string): T {
  object.name = name;
  object.userData.component = true;
  return object;
}

function mesh(
  name: string,
  geometry: BufferGeometry,
  material: Material,
  castShadow = true,
) {
  const result = component(new Mesh(geometry, material), name);
  result.castShadow = castShadow;
  result.receiveShadow = true;
  return result;
}

function detail(
  geometry: BufferGeometry,
  material: Material,
  position: [number, number, number],
  rotation: [number, number, number] = [0, 0, 0],
) {
  const result = new Mesh(geometry, material);
  result.position.set(...position);
  result.rotation.set(...rotation);
  result.castShadow = true;
  result.receiveShadow = true;
  return result;
}

function cylinderBetween(
  name: string,
  start: Vector3,
  end: Vector3,
  radius: number,
  material: Material,
) {
  const direction = end.clone().sub(start);
  const result = mesh(
    name,
    new CylinderGeometry(radius, radius, direction.length(), 20),
    material,
  );
  result.position.copy(start).add(end).multiplyScalar(0.5);
  result.quaternion.copy(
    new Quaternion().setFromUnitVectors(Y_AXIS, direction.normalize()),
  );
  return result;
}

function annularGuardGeometry() {
  const outer = 0.222;
  const inner = 0.105;
  const start = MathUtils.degToRad(18);
  const end = MathUtils.degToRad(202);
  const shape = new Shape();
  shape.moveTo(Math.cos(start) * outer, Math.sin(start) * outer);
  shape.absarc(0, 0, outer, start, end, false);
  shape.lineTo(Math.cos(end) * inner, Math.sin(end) * inner);
  shape.absarc(0, 0, inner, end, start, true);
  shape.closePath();
  const geometry = new ExtrudeGeometry(shape, {
    depth: 0.018,
    bevelEnabled: true,
    bevelSegments: 2,
    bevelSize: 0.008,
    bevelThickness: 0.006,
    curveSegments: 32,
  });
  geometry.center();
  geometry.rotateX(Math.PI / 2);
  return geometry;
}

function roundedExtrudedBoxGeometry(
  width: number,
  height: number,
  depth: number,
  radius: number,
) {
  const shape = new Shape();
  shape.moveTo(-width / 2 + radius, -height / 2);
  shape.lineTo(width / 2 - radius, -height / 2);
  shape.quadraticCurveTo(width / 2, -height / 2, width / 2, -height / 2 + radius);
  shape.lineTo(width / 2, height / 2 - radius);
  shape.quadraticCurveTo(width / 2, height / 2, width / 2 - radius, height / 2);
  shape.lineTo(-width / 2 + radius, height / 2);
  shape.quadraticCurveTo(-width / 2, height / 2, -width / 2, height / 2 - radius);
  shape.lineTo(-width / 2, -height / 2 + radius);
  shape.quadraticCurveTo(-width / 2, -height / 2, -width / 2 + radius, -height / 2);
  const geometry = new ExtrudeGeometry(shape, {
    depth,
    bevelEnabled: true,
    bevelSegments: 3,
    bevelSize: 0.008,
    bevelThickness: 0.008,
  });
  geometry.center();
  return geometry;
}

export function createStringTrimmer(): StringTrimmerAsset {
  const materials = createStringTrimmerMaterials();
  const root = component(new Group(), "StringTrimmerRoot");
  const presentation = component(new Group(), "PresentationRoot");
  presentation.rotation.x = MathUtils.degToRad(-2);
  root.add(presentation);

  const rearAssembly = component(new Group(), "RearAssembly");
  presentation.add(rearAssembly);

  const battery = mesh(
    "BatteryPack",
    roundedExtrudedBoxGeometry(0.18, 0.13, 0.1, 0.024),
    materials.GraphitePolymer,
  );
  battery.position.set(0, 0.89, -1.39);
  battery.rotation.x = MathUtils.degToRad(-8);
  battery.add(
    detail(
      new BoxGeometry(0.125, 0.072, 0.008),
      materials.OrangePaintedPolymer,
      [0, 0.006, 0.054],
    ),
    detail(
      new BoxGeometry(0.024, 0.024, 0.104),
      materials.MatteBlackRubber,
      [-0.057, -0.052, 0],
    ),
    detail(
      new BoxGeometry(0.024, 0.024, 0.104),
      materials.MatteBlackRubber,
      [0.057, -0.052, 0],
    ),
  );
  rearAssembly.add(battery);

  const batterySocket = mesh(
    "BatterySocket",
    new BoxGeometry(0.15, 0.075, 0.135, 3, 2, 3),
    materials.DarkMechanicalMetal,
  );
  batterySocket.position.set(0, 0.94, -1.32);
  batterySocket.rotation.x = MathUtils.degToRad(-8);
  rearAssembly.add(batterySocket);

  const motorHousing = mesh(
    "MotorHousing",
    new CapsuleGeometry(0.105, 0.18, 8, 24),
    materials.GraphitePolymer,
  );
  motorHousing.position.set(0, 0.96, -1.2);
  motorHousing.rotation.x = Math.PI / 2;
  motorHousing.add(
    detail(
      new CylinderGeometry(0.084, 0.092, 0.028, 24),
      materials.DarkMechanicalMetal,
      [0, 0.14, 0],
    ),
    detail(
      new TorusGeometry(0.085, 0.013, 8, 24),
      materials.DarkMechanicalMetal,
      [0, -0.13, 0],
      [Math.PI / 2, 0, 0],
    ),
    detail(
      roundedExtrudedBoxGeometry(0.16, 0.11, 0.012, 0.018),
      materials.OrangePaintedPolymer,
      [0.104, 0, 0],
      [0, Math.PI / 2, 0],
    ),
    detail(
      roundedExtrudedBoxGeometry(0.16, 0.11, 0.012, 0.018),
      materials.OrangePaintedPolymer,
      [-0.104, 0, 0],
      [0, -Math.PI / 2, 0],
    ),
  );
  rearAssembly.add(motorHousing);

  const rearGrip = mesh(
    "RearGrip",
    new CapsuleGeometry(0.047, 0.19, 6, 18),
    materials.MatteBlackRubber,
  );
  rearGrip.position.set(0, 0.9, -1.02);
  rearGrip.rotation.x = MathUtils.degToRad(68);
  rearGrip.add(
    detail(
      new TorusGeometry(0.048, 0.009, 8, 20),
      materials.DarkMechanicalMetal,
      [0, 0.105, 0],
      [Math.PI / 2, 0, 0],
    ),
  );
  rearAssembly.add(rearGrip);

  const trigger = mesh(
    "Trigger",
    new BoxGeometry(0.035, 0.045, 0.07),
    materials.OrangePaintedPolymer,
  );
  trigger.position.set(0, 0.846, -0.98);
  trigger.rotation.x = MathUtils.degToRad(-18);
  rearAssembly.add(trigger);

  const shaftAssembly = component(new Group(), "ShaftAssembly");
  presentation.add(shaftAssembly);
  const shaftRear = new Vector3(0, 0.9, -0.96);
  const couplingPoint = new Vector3(0, 0.57, -0.62);
  const shaftFront = new Vector3(0, 0.16, 0.025);
  shaftAssembly.add(
    cylinderBetween(
      "UpperShaft",
      shaftRear,
      couplingPoint,
      0.021,
      materials.BrushedMetal,
    ),
  );

  const shaftCoupling = cylinderBetween(
    "ShaftCoupling",
    new Vector3(0, 0.618, -0.684),
    new Vector3(0, 0.523, -0.555),
    0.035,
    materials.GraphitePolymer,
  );
  shaftCoupling.add(
    detail(
      new TorusGeometry(0.034, 0.008, 8, 20),
      materials.OrangePaintedPolymer,
      [0, 0.04, 0],
      [Math.PI / 2, 0, 0],
    ),
    detail(
      new TorusGeometry(0.034, 0.008, 8, 20),
      materials.OrangePaintedPolymer,
      [0, -0.04, 0],
      [Math.PI / 2, 0, 0],
    ),
  );
  shaftAssembly.add(shaftCoupling);
  shaftAssembly.add(
    cylinderBetween(
      "LowerShaft",
      couplingPoint,
      shaftFront,
      0.02,
      materials.BrushedMetal,
    ),
  );

  const assistPath = new CatmullRomCurve3([
    new Vector3(-0.12, 0, 0),
    new Vector3(-0.115, 0.115, 0),
    new Vector3(0, 0.155, 0),
    new Vector3(0.115, 0.115, 0),
    new Vector3(0.12, 0, 0),
  ]);
  const assistHandle = mesh(
    "FrontAssistHandle",
    new TubeGeometry(assistPath, 36, 0.019, 10, false),
    materials.MatteBlackRubber,
  );
  assistHandle.position.set(0, 0.65, -0.61);
  assistHandle.rotation.x = MathUtils.degToRad(-48);
  assistHandle.add(
    detail(
      new CylinderGeometry(0.034, 0.034, 0.105, 18),
      materials.GraphitePolymer,
      [0, -0.02, 0],
      [Math.PI / 2, 0, 0],
    ),
  );
  shaftAssembly.add(assistHandle);

  const cuttingAssembly = component(new Group(), "CuttingAssembly");
  presentation.add(cuttingAssembly);
  const cuttingPivot = component(new Group(), "CuttingHeadPivot");
  cuttingPivot.position.set(0, 0.075, 0.11);
  const headJoint = cylinderBetween(
    "",
    new Vector3(0, 0.09, -0.085),
    new Vector3(0, 0.055, -0.008),
    0.032,
    materials.DarkMechanicalMetal,
  );
  headJoint.userData.component = false;
  cuttingPivot.add(headJoint);
  cuttingAssembly.add(cuttingPivot);

  const cuttingHead = mesh(
    "CuttingHead",
    new CylinderGeometry(0.098, 0.085, 0.072, 32),
    materials.GraphitePolymer,
  );
  cuttingHead.position.y = 0.052;
  cuttingHead.add(
    detail(
      new CylinderGeometry(0.055, 0.075, 0.025, 24),
      materials.OrangePaintedPolymer,
      [0, 0.046, 0],
    ),
    detail(
      new TorusGeometry(0.083, 0.008, 8, 28),
      materials.DarkMechanicalMetal,
      [0, 0.005, 0],
      [Math.PI / 2, 0, 0],
    ),
  );
  cuttingPivot.add(cuttingHead);

  const lineDisc = mesh(
    "CuttingLineDisc",
    new BoxGeometry(0.38, 0.006, 0.007),
    materials.CuttingLine,
    false,
  );
  lineDisc.position.y = 0.012;
  lineDisc.add(
    detail(
      new BoxGeometry(0.007, 0.006, 0.38),
      materials.CuttingLine,
      [0, 0, 0],
    ),
  );
  cuttingPivot.add(lineDisc);

  const guard = mesh(
    "ProtectiveGuard",
    annularGuardGeometry(),
    materials.OrangePaintedPolymer,
  );
  guard.position.set(0, 0.095, -0.015);
  guard.rotation.y = MathUtils.degToRad(4);
  guard.add(
    detail(
      new TorusGeometry(0.207, 0.008, 6, 36, MathUtils.degToRad(184)),
      materials.MatteBlackRubber,
      [0, -0.012, 0],
      [Math.PI / 2, 0, MathUtils.degToRad(18)],
    ),
  );
  cuttingPivot.add(guard);

  const debrisSocket = mesh(
    "DebrisSocket",
    new SphereGeometry(0.018, 12, 8),
    materials.DarkMechanicalMetal,
  );
  debrisSocket.position.set(-0.135, 0.08, -0.075);
  cuttingPivot.add(debrisSocket);

  const groundContact = component(new Object3D(), "GroundContactReference");
  root.add(groundContact);

  const collisionProxy = mesh(
    "CollisionProxy",
    new CapsuleGeometry(0.11, 1.4, 4, 12),
    materials.GraphitePolymer,
    false,
  );
  collisionProxy.position.set(0, 0.52, -0.65);
  collisionProxy.rotation.x = MathUtils.degToRad(51);
  collisionProxy.visible = false;
  root.add(collisionProxy);

  return { root, materials };
}

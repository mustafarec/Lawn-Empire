import {
  BoxGeometry,
  CatmullRomCurve3,
  CapsuleGeometry,
  CylinderGeometry,
  ExtrudeGeometry,
  Group,
  MathUtils,
  Mesh,
  Object3D,
  Quaternion,
  Shape,
  TorusGeometry,
  TubeGeometry,
  Vector3,
  type BufferGeometry,
  type Material,
} from "three";
import { createSprayGun } from "./createSprayGun";
import { createPressureWasherMaterials, type PressureWasherMaterials } from "./materials";

const yAxis = new Vector3(0, 1, 0);

function part<T extends Object3D>(object: T, name: string): T {
  object.name = name;
  object.userData.component = true;
  return object;
}

function mesh(name: string, geometry: BufferGeometry, material: Material, castShadow = true) {
  const result = part(new Mesh(geometry, material), name);
  result.castShadow = castShadow;
  result.receiveShadow = true;
  return result;
}

function roundedBox(width: number, height: number, depth: number, radius: number) {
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
  const result = new ExtrudeGeometry(shape, {
    depth,
    bevelEnabled: true,
    bevelSegments: 3,
    bevelSize: 0.01,
    bevelThickness: 0.01,
    curveSegments: 16,
  });
  result.center();
  return result;
}

function cylinderBetween(name: string, start: Vector3, end: Vector3, radius: number, material: Material) {
  const direction = end.clone().sub(start);
  const result = mesh(name, new CylinderGeometry(radius, radius, direction.length(), 18), material);
  result.position.copy(start).add(end).multiplyScalar(0.5);
  result.quaternion.copy(new Quaternion().setFromUnitVectors(yAxis, direction.normalize()));
  return result;
}

function coilCurve(radius: number, turns: number, yStart: number, yStep: number) {
  const points: Vector3[] = [];
  const steps = 84;
  for (let index = 0; index <= steps; index += 1) {
    const t = index / steps;
    const angle = t * Math.PI * 2 * turns;
    points.push(new Vector3(Math.cos(angle) * radius, yStart + t * yStep, Math.sin(angle) * radius));
  }
  return new CatmullRomCurve3(points, false, "centripetal", 0.5);
}

export interface PressureWasherAsset {
  root: Group;
  materials: PressureWasherMaterials;
}

export function createPressureWasher(): PressureWasherAsset {
  const materials = createPressureWasherMaterials();
  const root = part(new Group(), "PressureWasherRoot");
  const presentation = part(new Group(), "PresentationRoot");
  presentation.rotation.x = MathUtils.degToRad(-1.5);
  root.add(presentation);

  const chassis = part(new Group(), "ChassisAssembly");
  presentation.add(chassis);
  const mainFrame = mesh("MainFrame", roundedBox(0.42, 0.58, 0.37, 0.055), materials.GraphitePolymer);
  mainFrame.position.set(0, 0.405, -0.035);
  chassis.add(mainFrame);
  const lowerBumper = mesh("LowerBumper", roundedBox(0.45, 0.12, 0.38, 0.035), materials.MatteBlackRubber);
  lowerBumper.position.set(0, 0.105, -0.035);
  chassis.add(lowerBumper);
  const servicePanel = mesh("FrontServicePanel", roundedBox(0.295, 0.32, 0.025, 0.04), materials.OrangePaintedPolymer);
  servicePanel.position.set(0, 0.42, 0.163);
  chassis.add(servicePanel);
  const serviceInset = mesh("ServicePanelInset", roundedBox(0.215, 0.17, 0.012, 0.027), materials.DarkMechanicalMetal);
  serviceInset.position.set(0, 0.44, 0.182);
  chassis.add(serviceInset);

  const wheelAxle = mesh("WheelAxle", new CylinderGeometry(0.024, 0.024, 0.48, 16), materials.DarkMechanicalMetal);
  wheelAxle.position.set(0, 0.135, -0.105);
  wheelAxle.rotation.z = Math.PI / 2;
  chassis.add(wheelAxle);
  for (const side of [-1, 1]) {
    const wheel = mesh(side < 0 ? "LeftWheel" : "RightWheel", new CylinderGeometry(0.126, 0.126, 0.064, 24), materials.WheelRubber);
    wheel.position.set(side * 0.242, 0.137, -0.105);
    wheel.rotation.z = Math.PI / 2;
    const hub = mesh(side < 0 ? "LeftWheelHub" : "RightWheelHub", new CylinderGeometry(0.057, 0.057, 0.069, 20), materials.BrushedMetal);
    hub.rotation.z = Math.PI / 2;
    hub.position.x = side * 0.002;
    wheel.add(hub);
    const cap = mesh(side < 0 ? "LeftWheelCap" : "RightWheelCap", new CylinderGeometry(0.024, 0.024, 0.072, 14), materials.OrangePaintedPolymer);
    cap.rotation.z = Math.PI / 2;
    cap.position.x = side * 0.002;
    wheel.add(cap);
    chassis.add(wheel);
  }
  const handlePivot = part(new Group(), "HandlePivot");
  handlePivot.position.set(0, 0.665, -0.085);
  chassis.add(handlePivot);
  const handlePath = new CatmullRomCurve3([
    new Vector3(-0.15, 0, 0), new Vector3(-0.15, 0.19, 0), new Vector3(-0.12, 0.23, 0),
    new Vector3(0.12, 0.23, 0), new Vector3(0.15, 0.19, 0), new Vector3(0.15, 0, 0),
  ]);
  const handle = mesh("CarryHandle", new TubeGeometry(handlePath, 48, 0.024, 10, false), materials.MatteBlackRubber);
  handle.position.z = -0.095;
  handlePivot.add(handle);
  const leftJoint = mesh("HandleLeftJoint", new CylinderGeometry(0.039, 0.039, 0.04, 16), materials.OrangePaintedPolymer);
  leftJoint.position.set(-0.15, 0, -0.095);
  leftJoint.rotation.z = Math.PI / 2;
  handlePivot.add(leftJoint);
  const rightJoint = mesh("HandleRightJoint", new CylinderGeometry(0.039, 0.039, 0.04, 16), materials.OrangePaintedPolymer);
  rightJoint.position.set(0.15, 0, -0.095);
  rightJoint.rotation.z = Math.PI / 2;
  handlePivot.add(rightJoint);

  const pump = part(new Group(), "PumpAssembly");
  presentation.add(pump);
  const motor = mesh("MotorHousing", new CapsuleGeometry(0.115, 0.2, 8, 24), materials.GraphitePolymer);
  motor.position.set(0, 0.5, -0.125);
  motor.rotation.z = Math.PI / 2;
  pump.add(motor);
  const pumpHousing = mesh("PumpHousing", new CylinderGeometry(0.09, 0.105, 0.16, 24), materials.DarkMechanicalMetal);
  pumpHousing.position.set(0, 0.48, 0.12);
  pumpHousing.rotation.x = Math.PI / 2;
  pump.add(pumpHousing);
  const ventLeft = mesh("VentLeft", roundedBox(0.075, 0.11, 0.008, 0.012), materials.MatteBlackRubber);
  ventLeft.position.set(-0.187, 0.52, -0.05);
  ventLeft.rotation.y = -Math.PI / 2;
  pump.add(ventLeft);
  const ventRight = mesh("VentRight", roundedBox(0.075, 0.11, 0.008, 0.012), materials.MatteBlackRubber);
  ventRight.position.set(0.187, 0.52, -0.05);
  ventRight.rotation.y = Math.PI / 2;
  pump.add(ventRight);
  const inlet = mesh("WaterInletSocket", new CylinderGeometry(0.032, 0.032, 0.06, 18), materials.WaterConnectionMetal);
  inlet.position.set(-0.105, 0.29, 0.195);
  inlet.rotation.x = Math.PI / 2;
  pump.add(inlet);
  const outlet = mesh("PressureOutletSocket", new CylinderGeometry(0.028, 0.028, 0.07, 18), materials.WaterConnectionMetal);
  outlet.position.set(0.1, 0.59, 0.185);
  outlet.rotation.x = Math.PI / 2;
  pump.add(outlet);

  const hoseAssembly = part(new Group(), "HoseAssembly");
  presentation.add(hoseAssembly);
  const reelPivot = part(new Group(), "HoseReelPivot");
  reelPivot.position.set(0, 0.545, 0.2);
  hoseAssembly.add(reelPivot);
  const reel = mesh("HoseReel", new CylinderGeometry(0.14, 0.14, 0.06, 28), materials.DarkMechanicalMetal);
  reel.rotation.x = Math.PI / 2;
  reelPivot.add(reel);
  const coil = mesh("HoseCoil", new TubeGeometry(coilCurve(0.115, 3, -0.018, 0.03), 96, 0.012, 8, false), materials.HoseRubber);
  coil.rotation.x = Math.PI / 2;
  reelPivot.add(coil);
  const reelHandle = mesh("ReelHandle", new TorusGeometry(0.062, 0.013, 8, 18, Math.PI), materials.OrangePaintedPolymer);
  reelHandle.position.set(0.155, 0.035, 0);
  reelHandle.rotation.y = Math.PI / 2;
  reelPivot.add(reelHandle);
  const hoseSocket = part(new Object3D(), "HoseConnectionSocket");
  hoseSocket.position.set(0.105, 0.545, 0.235);
  hoseAssembly.add(hoseSocket);

  const sprayTool = createSprayGun(materials);
  presentation.add(sprayTool.assembly);

  const cableAssembly = part(new Group(), "CableStorageAssembly");
  presentation.add(cableAssembly);
  const powerCable = mesh("PowerCableCoil", new TubeGeometry(coilCurve(0.075, 2.2, -0.012, 0.018), 72, 0.009, 7, false), materials.HoseRubber);
  powerCable.position.set(-0.18, 0.62, -0.125);
  powerCable.rotation.y = Math.PI / 2;
  cableAssembly.add(powerCable);
  const hookPath = new CatmullRomCurve3([
    new Vector3(-0.035, 0, 0), new Vector3(-0.035, 0.055, 0), new Vector3(0, 0.07, 0), new Vector3(0.035, 0.055, 0), new Vector3(0.035, 0, 0),
  ]);
  const hooks = mesh("CableHooks", new TubeGeometry(hookPath, 20, 0.012, 8, false), materials.OrangePaintedPolymer);
  hooks.position.set(-0.215, 0.6, -0.11);
  hooks.rotation.y = Math.PI / 2;
  cableAssembly.add(hooks);

  const ground = part(new Object3D(), "GroundContactReference");
  root.add(ground);
  const collision = mesh("CollisionProxy", new BoxGeometry(0.44, 0.7, 0.4), materials.GraphitePolymer, false);
  collision.position.set(0, 0.35, -0.035);
  collision.visible = false;
  root.add(collision);

  return { root, materials };
}

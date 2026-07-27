import { BoxGeometry, CapsuleGeometry, CylinderGeometry, Group, Mesh, Object3D, Quaternion, TorusGeometry, Vector3, type BufferGeometry, type Material } from "three";
import type { PressureWasherMaterials } from "./materials";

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

function cylinderBetween(name: string, start: Vector3, end: Vector3, radius: number, material: Material) {
  const direction = end.clone().sub(start);
  const result = mesh(name, new CylinderGeometry(radius, radius, direction.length(), 16), material);
  result.position.copy(start).add(end).multiplyScalar(0.5);
  result.quaternion.copy(new Quaternion().setFromUnitVectors(yAxis, direction.normalize()));
  return result;
}

export interface SprayToolAsset {
  assembly: Group;
  gun: Group;
  wand: Group;
  spraySocket: Object3D;
}

export function createSprayGun(materials: PressureWasherMaterials): SprayToolAsset {
  const assembly = part(new Group(), "SprayToolAssembly");
  assembly.position.set(0.255, 0.52, 0.055);
  assembly.rotation.y = -0.08;

  const gun = part(new Group(), "SprayGun");
  gun.rotation.y = 0.06;
  assembly.add(gun);

  const gunBody = mesh("GunBody", new CapsuleGeometry(0.047, 0.2, 6, 18), materials.GraphitePolymer);
  gunBody.position.set(0, 0.012, 0.005);
  gunBody.rotation.z = Math.PI / 2;
  gun.add(gunBody);
  const rearGrip = mesh("RearGrip", new CapsuleGeometry(0.035, 0.11, 5, 14), materials.MatteBlackRubber);
  rearGrip.position.set(-0.058, -0.095, -0.002);
  rearGrip.rotation.z = -0.36;
  gun.add(rearGrip);
  const trigger = mesh("Trigger", new BoxGeometry(0.022, 0.066, 0.026), materials.OrangePaintedPolymer);
  trigger.position.set(0.006, -0.062, 0.01);
  trigger.rotation.z = -0.28;
  gun.add(trigger);
  const hoseSocket = mesh("GunHoseSocket", new CylinderGeometry(0.026, 0.026, 0.055, 16), materials.WaterConnectionMetal);
  hoseSocket.position.set(-0.142, -0.018, 0.004);
  hoseSocket.rotation.z = Math.PI / 2;
  gun.add(hoseSocket);
  const wandSocket = part(new Object3D(), "GunToWandSocket");
  wandSocket.position.set(0.15, 0.012, 0);
  gun.add(wandSocket);

  const wand = part(new Group(), "SprayWand");
  wand.position.copy(wandSocket.position);
  gun.add(wand);
  wand.add(cylinderBetween("WandTube", new Vector3(0, 0, 0), new Vector3(0, 0, 0.7), 0.017, materials.BrushedMetal));
  const nozzle = mesh("NozzleHead", new CylinderGeometry(0.028, 0.022, 0.075, 18), materials.DarkMechanicalMetal);
  nozzle.position.set(0, 0, 0.735);
  nozzle.rotation.x = Math.PI / 2;
  wand.add(nozzle);
  const spraySocket = part(new Object3D(), "WaterSpraySocket");
  spraySocket.position.set(0, 0, 0.782);
  wand.add(spraySocket);

  const collision = mesh("SprayToolCollisionProxy", new BoxGeometry(0.12, 0.15, 0.92), materials.GraphitePolymer, false);
  collision.position.set(0, -0.05, 0.42);
  collision.visible = false;
  gun.add(collision);

  return { assembly, gun, wand, spraySocket };
}

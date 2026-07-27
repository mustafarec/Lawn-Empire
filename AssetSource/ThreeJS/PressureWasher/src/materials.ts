import { Color, MeshPhysicalMaterial, MeshStandardMaterial, type Material } from "three";

export type PressureWasherMaterials = ReturnType<typeof createPressureWasherMaterials>;

export function createPressureWasherMaterials() {
  return {
    OrangePaintedPolymer: new MeshPhysicalMaterial({ name: "OrangePaintedPolymer", color: new Color("#ef6a24"), roughness: 0.4, metalness: 0.02, clearcoat: 0.16, clearcoatRoughness: 0.5 }),
    GraphitePolymer: new MeshStandardMaterial({ name: "GraphitePolymer", color: new Color("#30353a"), roughness: 0.58, metalness: 0.05 }),
    MatteBlackRubber: new MeshStandardMaterial({ name: "MatteBlackRubber", color: new Color("#151719"), roughness: 0.86, metalness: 0 }),
    BrushedMetal: new MeshStandardMaterial({ name: "BrushedMetal", color: new Color("#a9b0b4"), roughness: 0.33, metalness: 0.72 }),
    DarkMechanicalMetal: new MeshStandardMaterial({ name: "DarkMechanicalMetal", color: new Color("#24282b"), roughness: 0.36, metalness: 0.65 }),
    HoseRubber: new MeshStandardMaterial({ name: "HoseRubber", color: new Color("#202427"), roughness: 0.76, metalness: 0 }),
    WheelRubber: new MeshStandardMaterial({ name: "WheelRubber", color: new Color("#121416"), roughness: 0.92, metalness: 0 }),
    WaterConnectionMetal: new MeshStandardMaterial({ name: "WaterConnectionMetal", color: new Color("#7f969e"), roughness: 0.27, metalness: 0.84 }),
  };
}

export function setMaterialWireframe(materials: PressureWasherMaterials, enabled: boolean) {
  Object.values(materials).forEach((material: Material) => {
    if ("wireframe" in material) material.wireframe = enabled;
  });
}

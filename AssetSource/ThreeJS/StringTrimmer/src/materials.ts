import {
  Color,
  MeshPhysicalMaterial,
  MeshStandardMaterial,
  type Material,
} from "three";

export type StringTrimmerMaterials = ReturnType<typeof createStringTrimmerMaterials>;

export function createStringTrimmerMaterials() {
  const OrangePaintedPolymer = new MeshPhysicalMaterial({
    name: "OrangePaintedPolymer",
    color: new Color("#ef6a24"),
    roughness: 0.38,
    metalness: 0.02,
    clearcoat: 0.18,
    clearcoatRoughness: 0.48,
  });
  const GraphitePolymer = new MeshStandardMaterial({
    name: "GraphitePolymer",
    color: new Color("#30353a"),
    roughness: 0.58,
    metalness: 0.05,
  });
  const MatteBlackRubber = new MeshStandardMaterial({
    name: "MatteBlackRubber",
    color: new Color("#151719"),
    roughness: 0.86,
    metalness: 0,
  });
  const BrushedMetal = new MeshStandardMaterial({
    name: "BrushedMetal",
    color: new Color("#a9b0b4"),
    roughness: 0.32,
    metalness: 0.72,
  });
  const DarkMechanicalMetal = new MeshStandardMaterial({
    name: "DarkMechanicalMetal",
    color: new Color("#24282b"),
    roughness: 0.34,
    metalness: 0.66,
  });
  const CuttingLine = new MeshStandardMaterial({
    name: "CuttingLine",
    color: new Color("#d8ed69"),
    roughness: 0.46,
    metalness: 0,
    transparent: true,
    opacity: 0.82,
  });

  return {
    OrangePaintedPolymer,
    GraphitePolymer,
    MatteBlackRubber,
    BrushedMetal,
    DarkMechanicalMetal,
    CuttingLine,
  };
}

export function setMaterialWireframe(
  materials: StringTrimmerMaterials,
  enabled: boolean,
) {
  Object.values(materials).forEach((material: Material) => {
    if ("wireframe" in material) {
      material.wireframe = enabled;
    }
  });
}


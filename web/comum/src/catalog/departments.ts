/** O mínimo da árvore de categorias: o PDV recebe sem o markup. */
interface Node {
  id: number;
  name: string;
  children: Node[];
}

export interface Department {
  id: number;
  name: string;
  color: string;
}

/** Cores com contraste sobre branco; a cor nunca aparece sem o nome ao lado. */
const palette = [
  '#b8652a',
  '#2b7fa8',
  '#5a7f2e',
  '#8a4a94',
  '#a8324e',
  '#2f6f66',
  '#8a6d1d',
  '#4b5fbf',
];

/** A mesma cor para o mesmo departamento em todas as telas, mesmo depois de criar ou excluir outros. */
export const departmentColor = (id: number): string => palette[id % palette.length];

/** Para cada departamento, seção e categoria, o departamento a que pertence. */
export function departmentIndex(tree: Node[]): Map<number, Department> {
  const index = new Map<number, Department>();
  const add = (node: Node, department: Department) => {
    index.set(node.id, department);
    node.children.forEach((child) => add(child, department));
  };
  tree.forEach((root) =>
    add(root, { id: root.id, name: root.name, color: departmentColor(root.id) }),
  );
  return index;
}

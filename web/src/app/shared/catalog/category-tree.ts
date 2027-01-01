import type { Schema } from '../../core/api/api';

type Node = Schema['CategoryTreeResponse'];
export interface FlatCategory {
  id: number;
  name: string;
  path: string;
  depth: number;
  node: Node;
  parentId: number | null;
}

/** Árvore em lista, na ordem em que aparece, com a profundidade para recuar. */
export function flatten(
  nodes: Node[],
  depth = 0,
  prefix = '',
  parentId: number | null = null,
): FlatCategory[] {
  return nodes.flatMap((node) => {
    const path = prefix + node.name;
    return [
      { id: node.id, name: node.name, path, depth, node, parentId },
      ...flatten(node.children, depth + 1, `${path} > `, node.id),
    ];
  });
}

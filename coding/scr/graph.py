"""Visibility-graph topology and metrics without geometry dependencies."""

from __future__ import annotations

from collections import deque
from collections.abc import Hashable, Iterable
from math import fsum
from typing import Dict, Generic, Optional, Set, TypeVar


Node = TypeVar("Node", bound=Hashable)


class VisibilityGraph(Generic[Node]):
    """Directed or undirected unweighted visibility graph."""

    def __init__(self, *, directed: bool = False) -> None:
        self.directed = directed
        self._adjacency: Dict[Node, Set[Node]] = {}

    @property
    def nodes(self) -> tuple[Node, ...]:
        return tuple(self._adjacency)

    def add_node(self, node: Node) -> None:
        self._adjacency.setdefault(node, set())

    def add_edge(self, source: Node, target: Node) -> None:
        if source == target:
            return
        self.add_node(source)
        self.add_node(target)
        self._adjacency[source].add(target)
        if not self.directed:
            self._adjacency[target].add(source)

    def neighbors(self, node: Node) -> frozenset[Node]:
        return frozenset(self._adjacency[node])

    def connectivity(self, node: Node, targets: Optional[Iterable[Node]] = None) -> int:
        if targets is None:
            return len(self._adjacency[node])
        target_set = set(targets)
        target_set.discard(node)
        return len(self._adjacency[node].intersection(target_set))

    def connectivity_index(
        self,
        node: Node,
        targets: Optional[Iterable[Node]] = None,
    ) -> Optional[float]:
        target_set = set(self._adjacency if targets is None else targets)
        target_set.discard(node)
        if not target_set:
            return None
        return self.connectivity(node, target_set) / len(target_set)

    def shortest_path_lengths(self, source: Node) -> Dict[Node, int]:
        if source not in self._adjacency:
            raise KeyError(source)
        distances = {source: 0}
        queue = deque([source])
        while queue:
            current = queue.popleft()
            next_distance = distances[current] + 1
            for neighbor in self._adjacency[current]:
                if neighbor not in distances:
                    distances[neighbor] = next_distance
                    queue.append(neighbor)
        return distances

    def targeted_integration(
        self,
        node: Node,
        targets: Optional[Iterable[Node]] = None,
    ) -> Optional[float]:
        """Return M / total shortest-path depth for reachable target nodes."""

        target_set = set(self._adjacency if targets is None else targets)
        target_set.discard(node)
        if not target_set:
            return None
        distances = self.shortest_path_lengths(node)
        if any(target not in distances for target in target_set):
            return None
        total_depth = fsum(distances[target] for target in target_set)
        return len(target_set) / total_depth if total_depth > 0.0 else None

    def harmonic_closeness(
        self,
        node: Node,
        targets: Optional[Iterable[Node]] = None,
    ) -> Optional[float]:
        """Disconnected-safe normalized closeness based on reciprocal depth."""

        target_set = set(self._adjacency if targets is None else targets)
        target_set.discard(node)
        if not target_set:
            return None
        distances = self.shortest_path_lengths(node)
        return fsum(1.0 / distances[t] for t in target_set if t in distances) / len(target_set)

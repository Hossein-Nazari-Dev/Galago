from __future__ import annotations

import unittest

from scr.graph import VisibilityGraph
from scr.metrics import compute_embodied_metrics
from scr.models import PyramidSample, SurfaceOrientation, classify_surface_orientation


class OrientationTests(unittest.TestCase):
    def test_paper_thresholds(self) -> None:
        self.assertEqual(classify_surface_orientation(-1.0), SurfaceOrientation.TOP)
        self.assertEqual(classify_surface_orientation(1.0), SurfaceOrientation.BOTTOM)
        self.assertEqual(classify_surface_orientation(0.0), SurfaceOrientation.VERTICAL)
        self.assertEqual(classify_surface_orientation(0.5), SurfaceOrientation.OTHER)


class MetricTests(unittest.TestCase):
    def test_unit_cube_center(self) -> None:
        samples = [
            PyramidSample(1.0, 0.5, SurfaceOrientation.TOP),
            PyramidSample(1.0, 0.5, SurfaceOrientation.BOTTOM),
            *[PyramidSample(1.0, 0.5, SurfaceOrientation.VERTICAL) for _ in range(4)],
        ]
        result = compute_embodied_metrics(samples)
        self.assertAlmostEqual(result.vertical_to_horizontal_ratio, 1.0)
        self.assertAlmostEqual(result.top_to_bottom_ratio, 1.0)
        self.assertAlmostEqual(result.visible_volume, 1.0)

    def test_eye_height_example(self) -> None:
        samples = [
            PyramidSample(6.25, 0.8, SurfaceOrientation.TOP),
            PyramidSample(6.25, 1.7, SurfaceOrientation.BOTTOM),
        ]
        result = compute_embodied_metrics(samples)
        self.assertAlmostEqual(result.top_to_bottom_ratio, 0.8 / 1.7)
        self.assertIsNone(result.vertical_to_horizontal_ratio)


class GraphTests(unittest.TestCase):
    def test_path_graph(self) -> None:
        graph = VisibilityGraph[int]()
        graph.add_edge(0, 1)
        graph.add_edge(1, 2)
        self.assertEqual(graph.connectivity(1), 2)
        self.assertAlmostEqual(graph.connectivity_index(1), 1.0)
        self.assertEqual(graph.shortest_path_lengths(0), {0: 0, 1: 1, 2: 2})
        self.assertAlmostEqual(graph.targeted_integration(0), 2.0 / 3.0)

    def test_directed_target_visibility(self) -> None:
        graph = VisibilityGraph[str](directed=True)
        graph.add_edge("occupiable", "visible-only")
        self.assertEqual(graph.connectivity("occupiable"), 1)
        self.assertEqual(graph.connectivity("visible-only"), 0)


if __name__ == "__main__":
    unittest.main()

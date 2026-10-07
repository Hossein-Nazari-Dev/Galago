class HeatmapDataReader:

    def __init__(self, heatmap):
        if heatmap is None:
            raise ValueError(
                "heatmap is required"
            )

        self.heatmap = heatmap


    @property
    def mesh(self):
        return getattr(
            self.heatmap,
            "mesh",
            None
        )


    @property
    def cell_indices(self):
        return list(
            getattr(
                self.heatmap,
                "cell_indices",
                []
            )
        )


    @property
    def cell_values(self):
        return list(
            getattr(
                self.heatmap,
                "cell_values",
                []
            )
        )


    @property
    def cell_colors(self):
        return list(
            getattr(
                self.heatmap,
                "cell_colors",
                []
            )
        )


    @property
    def blocked_cell_indices(self):
        return list(
            getattr(
                self.heatmap,
                "blocked_cell_indices",
                []
            )
        )


if __name__ == "__main__":
    # Inputs: heatmap
    reader = HeatmapDataReader(
        heatmap
    )

    # Outputs
    out = reader
    mesh = reader.mesh
    cell_indices = reader.cell_indices
    cell_values = reader.cell_values
    cell_colors = reader.cell_colors
    blocked_cell_indices = reader.blocked_cell_indices

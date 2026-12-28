using Galago.Grasshopper.Parameters;
using System.Drawing;
using System.Windows.Forms;
using Galago.Core.Display;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class HeatmapStyleComponent()
    : GalagoComponent("Heatmap Style", "MapStyle", "Set a reusable numeric color range and ordered color palette. Share a fixed range between heatmaps to compare the same metric.", "4 Results", "heatmap_style.png")
{
    private string _paletteName = HeatmapPalettes.DefaultName;

    public override Guid ComponentGuid => new("3264D789-622B-4412-9DA1-A23E01653C63");

    protected override void AppendAdditionalComponentMenuItems(ToolStripDropDown menu)
    {
        base.AppendAdditionalComponentMenuItems(menu);
        var presets = Menu_AppendItem(menu, "Palette (when Colors is empty)");
        foreach (var name in HeatmapPalettes.Names)
        {
            Menu_AppendItem(presets.DropDown, name, (_, _) =>
            {
                if (_paletteName == name) return;
                RecordUndoEvent("Change heatmap palette");
                _paletteName = name;
                ExpireSolution(true);
            }, true, _paletteName == name);
        }
    }

    public override bool Write(GH_IWriter writer)
    {
        writer.SetString("PalettePreset", _paletteName);
        return base.Write(writer);
    }

    public override bool Read(GH_IReader reader)
    {
        _paletteName = HeatmapPalettes.DefaultName;
        reader.TryGetString("PalettePreset", ref _paletteName);
        return base.Read(reader);
    }

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddIntervalParameter("Color Range", "Range", "Optional domain. Min and Max override the corresponding endpoints when connected.", GH_ParamAccess.item);
        p.AddColourParameter("Palette Colors", "Palette", "Optional custom colors, ordered from low to high with even spacing. Leave empty to use the preset selected in the component's right-click Palette menu. Supplied colors override the preset.", GH_ParamAccess.list);
        p.AddBooleanParameter("Reverse Palette", "Reverse", "Reverse low-to-high color order without reversing the numeric range.", GH_ParamAccess.item, false);
        p.AddIntegerParameter("Legend Steps", "Steps", "Number of labeled color swatches when Step is empty. Constant ranges use one.", GH_ParamAccess.item, 11);
        p.AddPlaneParameter("Legend Plane", "Plane", "Optional origin and orientation of the legend.", GH_ParamAccess.item);
        p.AddNumberParameter("Legend Size", "Size", "Optional height of one legend swatch in model units.", GH_ParamAccess.item);
        p.AddNumberParameter("Min", "Min", "Optional lower color limit. Values at or below it use the first palette color.", GH_ParamAccess.item);
        p.AddNumberParameter("Max", "Max", "Optional upper color limit. Values at or above it use the last palette color.", GH_ParamAccess.item);
        p.AddNumberParameter("Step", "Label Step", "Optional numeric spacing between legend labels. Both range endpoints are included.", GH_ParamAccess.item);
        p.AddIntegerParameter("Round Precision", "Precision", "Maximum decimal places on heatmap labels.", GH_ParamAccess.item, 4);
        p[0].Optional = true;
        p[1].Optional = true;
        p[4].Optional = true;
        p[5].Optional = true;
        p[6].Optional = true;
        p[7].Optional = true;
        p[8].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddParameter(new HeatmapStyleParameter(), "Style", "Style", "Connect to Heatmap's Style input.", GH_ParamAccess.item);
        p.AddColourParameter("Palette Colors", "Palette", "Resolved color stops in low-to-high order after reversal.", GH_ParamAccess.list);
        p.AddTextParameter("Range Mode", "Range Mode", "Automatic across grids in one result or fixed across results. See Deconstruct Heatmap for legend data.", GH_ParamAccess.item);
        p.AddTextParameter("Active Palette", "Preset", "Selected preset name or Custom; also indicates reversed color order.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Message = _paletteName;
        var range = Interval.Unset;
        var hasRange = da.GetData(0, ref range);
        var colors = new List<Color>();
        da.GetDataList(1, colors);
        var reverse = false;
        da.GetData(2, ref reverse);
        var legendSteps = 11;
        var legendPlane = Plane.Unset;
        var legendSize = 0.0;
        da.GetData(3, ref legendSteps);
        var hasLegendPlane = da.GetData(4, ref legendPlane);
        var hasLegendSize = da.GetData(5, ref legendSize);
        var min = 0.0;
        var max = 0.0;
        var step = 0.0;
        var precision = 4;
        var hasMin = da.GetData(6, ref min);
        var hasMax = da.GetData(7, ref max);
        var hasStep = da.GetData(8, ref step);
        da.GetData(9, ref precision);
        if (hasRange && !range.IsValid)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Color Range must contain valid finite numbers.");
            return;
        }
        try
        {
            var paletteName = colors.Count == 0 ? _paletteName : "Custom";
            Message = paletteName + (reverse ? " (reversed)" : "");
            var style = new HeatmapStyle(hasMin ? min : hasRange ? range.T0 : null,
                hasMax ? max : hasRange ? range.T1 : null,
                colors.Count == 0 ? HeatmapPalettes.GetColors(_paletteName) : colors, reverse, legendSteps,
                hasLegendPlane ? legendPlane : null, hasLegendSize ? legendSize : null, hasStep ? step : null, precision);
            da.SetData(0, new HeatmapStyleGoo(style));
            da.SetDataList(1, style.Colors);
            string Limit(double? value) => value.HasValue ? HeatmapStyle.FormatLabel(value.Value, precision) : "Auto";
            da.SetData(2, $"{Limit(style.Minimum)} to {Limit(style.Maximum)}");
            da.SetData(3, Message);
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}

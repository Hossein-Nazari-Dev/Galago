using System.Drawing;
using System.Windows.Forms;
using Calago.Core.Display;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class HeatmapStyleComponent()
    : CalagoComponent("Heatmap Style", "MapStyle", "Set a reusable numeric color range and ordered color palette. Share a fixed range between heatmaps to compare the same metric.", "Display")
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
        p.AddIntervalParameter("Color Range", "Range", "Optional fixed numeric range in metric units. Connect Construct Domain; leave empty for each heatmap's visible-cell minimum and maximum. Values outside the range use endpoint colors.", GH_ParamAccess.item);
        p.AddColourParameter("Palette Colors", "Colors", "Optional custom colors, ordered from low to high with even spacing. Leave empty to use the preset selected in the component's right-click Palette menu. Supplied colors override the preset.", GH_ParamAccess.list);
        p.AddBooleanParameter("Reverse Palette", "Reverse", "Reverse low-to-high color order without reversing the numeric range.", GH_ParamAccess.item, false);
        p[0].Optional = true;
        p[1].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddGenericParameter("Style", "Style", "Connect to Heatmap's Style input. Leave Heatmap's old minimum and maximum inputs empty.", GH_ParamAccess.item);
        p.AddColourParameter("Palette Colors", "Colors", "Resolved color stops in low-to-high order after reversal.", GH_ParamAccess.list);
        p.AddTextParameter("Range Mode", "Mode", "Automatic range per heatmap, or a shared fixed numeric range. The resolved range and legend come from Heatmap.", GH_ParamAccess.item);
        p.AddTextParameter("Active Palette", "Palette", "Selected preset name or Custom; also indicates reversed color order.", GH_ParamAccess.item);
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
        if (hasRange && !range.IsValid)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Color Range must contain valid finite numbers.");
            return;
        }
        try
        {
            var paletteName = colors.Count == 0 ? _paletteName : "Custom";
            Message = paletteName + (reverse ? " (reversed)" : "");
            var style = new HeatmapStyle(hasRange ? range.T0 : null, hasRange ? range.T1 : null,
                colors.Count == 0 ? HeatmapPalettes.GetColors(_paletteName) : colors, reverse);
            da.SetData(0, style);
            da.SetDataList(1, style.Colors);
            da.SetData(2, hasRange ? $"Fixed: {range.T0:G6} to {range.T1:G6}" : "Automatic: visible-cell range of each heatmap");
            da.SetData(3, Message);
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}

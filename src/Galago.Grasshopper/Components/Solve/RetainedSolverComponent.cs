using System.Text.Json;
using Galago.Core.Results;
using Galago.Grasshopper.Parameters;
using Galago.Grasshopper.Scenes;
using GH_IO.Serialization;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract class RetainedSolverComponent(string name, string nickname, string description, string icon)
    : GalagoComponent(name, nickname, description, "3 Solve", icon)
{
    private readonly Dictionary<int, IsovistResultSet> results = [];
    private Dictionary<int, string> savedFolders = [];

    protected string CreateResultFolder(string root, string solver, int iteration) =>
        ResultFiles.CreateFolder(root, $"{solver} - {InstanceGuid:N}-{iteration}");

    protected IsovistResultSet? PublishPrevious(IGH_DataAccess da)
    {
        savedFolders.TryGetValue(da.Iteration, out var folder);
        if (!results.TryGetValue(da.Iteration, out var result) && folder is not null)
        {
            try
            {
                result = ResultFiles.Load(folder, Name);
                results[da.Iteration] = result;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or
                JsonException or ArgumentException or InvalidOperationException or FormatException or OverflowException or
                KeyNotFoundException or Microsoft.VisualBasic.FileIO.MalformedLineException)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Cannot reload last results. {error.Message}");
            }
        }
        if (result is null) return null;
        da.SetData(0, new ResultsGoo(result));
        if (folder is not null) da.SetData(1, folder);
        return result;
    }

    protected void PublishResult(IGH_DataAccess da, IsovistResultSet result)
    {
        results[da.Iteration] = result;
        savedFolders.Remove(da.Iteration);
        da.SetData(0, new ResultsGoo(result));
        da.SetData(1, "");
    }

    protected void PublishSavedFolder(IGH_DataAccess da, string folder)
    {
        savedFolders[da.Iteration] = folder;
        da.SetData(1, folder);
    }

    public override bool Write(GH_IWriter writer)
    {
        if (savedFolders.Count > 0) writer.SetString("SavedResultFolders", JsonSerializer.Serialize(savedFolders));
        return base.Write(writer);
    }

    public override bool Read(GH_IReader reader)
    {
        results.Clear();
        savedFolders = [];
        var stored = "";
        if (reader.TryGetString("SavedResultFolders", ref stored))
        {
            try { savedFolders = JsonSerializer.Deserialize<Dictionary<int, string>>(stored) ?? []; }
            catch (JsonException) { }
        }
        return base.Read(reader);
    }
}

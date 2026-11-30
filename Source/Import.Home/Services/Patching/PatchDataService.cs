// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchDataService.cs, is part of Jitendex.
//
// Jitendex is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation,
// either version 3 of the License or (at your option) any later version.
//
// Jitendex is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY,
// without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See the GNU Affero General Public License for more details.
//
// You should have received a copy of the GNU Affero General Public License along with Jitendex.
// If not, see <https://www.gnu.org/licenses/>.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jitendex.Data;
using Jitendex.Data.Home;

namespace Jitendex.Import.Home.Services.Patching;

internal abstract class PatchDataService<TRevisionRow> : IServiceUnit
{
    private readonly HomeContext _context;
    private readonly ServiceOptions _options;
    private readonly Table<TRevisionRow> _table;

    protected PatchDataService(HomeContext context, ServiceOptions options, Table<TRevisionRow> table)
    {
        _context = context;
        _options = options;
        _table = table;
    }

    protected abstract DataDirectory ParentDirectory { get; }
    protected abstract record PatchDataRows(List<TRevisionRow> RevisionRows);
    protected abstract record PatchData(int PatchId, byte[]? RevisionBytes);
    protected abstract TRevisionRow NewRevisionRow(int patchId, byte[] jsonDiff);
    protected abstract PatchDataRows NewPatchDataRows();
    protected abstract void AddOtherDataRows(PatchDataRows rows, JsonObject data);
    protected abstract void TableInsertOtherDataRows(PatchDataRows rows);
    protected abstract IEnumerable<PatchData> LoadDatabasePatches();
    protected abstract void AddOtherDataToExportObject(PatchData row, JsonObject obj);

    public async Task ImportAsync()
    {
        var patches = new Dictionary<int, byte[]>();

        foreach (var directory in GetPatchDirectory().EnumerateDirectories())
        {
            var idRange = 1000 * int.Parse(directory.Name);
            foreach (var file in directory.EnumerateFiles())
            {
                var basename = Path.GetFileNameWithoutExtension(file.Name);
                var id = idRange + int.Parse(basename);
                patches[id] = await File.ReadAllBytesAsync(file.FullName);
            }
        }

        var rows = NewPatchDataRows();

        foreach (var (patchId, bytes) in patches)
        {
            var data = (JsonObject)JsonNode.Parse(bytes)!;

            if (data.TryGetPropertyValue("revision", out var patch))
            {
                rows.RevisionRows.Add(NewRevisionRow(
                    patchId,
                    jsonDiff: JsonSerializer.SerializeToUtf8Bytes(patch)
                ));
            }

            AddOtherDataRows(rows, data);
        }

        _table.InsertItems(_context, rows.RevisionRows);
        TableInsertOtherDataRows(rows);
    }

    public async Task ExportAsync()
    {
        var patchDir = GetPatchDirectory();
        int directoryCount = (_context.JMdictPatches.Count() / 1000) + 1;

        for (int i = 0; i < directoryCount; i++)
            patchDir.CreateSubdirectory($"{i}");

        foreach (var patch in LoadDatabasePatches())
        {
            var obj = new JsonObject();

            if (patch.RevisionBytes is not null)
                obj["revision"] = JsonNode.Parse(patch.RevisionBytes);

            AddOtherDataToExportObject(patch, obj);

            var filepath = GetDataFilePath(patchDir.FullName, patch.PatchId);
            await using var stream = File.OpenWrite(filepath);
            JsonSerializer.Serialize(stream, obj, JsonSerializerOptions);
            stream.Write("\n"u8);
        }
    }

    private DirectoryInfo GetPatchDirectory()
        => _options.GetDirectory(ParentDirectory).CreateSubdirectory("patches");

    private string GetDataFilePath(string parentPath, int patchId)
    {
        var subdir = $"{patchId / 1000}";
        var filename = $"{patchId % 1000:D3}.json";
        return Path.Join(parentPath, subdir, filename);
    }

    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        WriteIndented = true,
        IndentSize = 4,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}

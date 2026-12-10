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

internal abstract class PatchDataService<TRow> : IServiceUnit
{
    private readonly HomeContext _context;
    private readonly ServiceOptions _options;
    private readonly Table<TRow> _table;

    protected PatchDataService(HomeContext context, ServiceOptions options, Table<TRow> table)
    {
        _context = context;
        _options = options;
        _table = table;
    }

    protected abstract DataDirectory ParentDirectory { get; }
    protected abstract string JsonPropertyName { get; }
    protected abstract IEnumerable<TRow> GetRows(int patchId, JsonNode? property);
    protected abstract IEnumerable<(int PatchId, JsonNode? Property)> LoadDatabasePatchProperties();

    public async Task ImportAsync()
    {
        var rows = new List<TRow>();

        foreach (var directory in GetPatchDirectory().EnumerateDirectories())
        {
            var idRange = 1000 * int.Parse(directory.Name);
            foreach (var file in directory.EnumerateFiles())
            {
                var basename = Path.GetFileNameWithoutExtension(file.Name);
                var id = idRange + int.Parse(basename);
                var obj = await ReadFileToObjectAsync(file.FullName);
                if (obj.TryGetPropertyValue(JsonPropertyName, out var propertyValue))
                {
                    rows.AddRange(GetRows(id, propertyValue));
                }
            }
        }

        _table.InsertItems(_context, rows);
    }

    public async Task ExportAsync()
    {
        var patchDir = GetPatchDirectory();
        int directoryCount = (_context.JMdictPatches.Count() / 1000) + 1;

        for (int i = 0; i < directoryCount; i++)
            patchDir.CreateSubdirectory($"{i}");

        foreach (var (patchId, property) in LoadDatabasePatchProperties())
        {
            var filepath = GetDataFilePath(patchDir.FullName, patchId);

            var obj = File.Exists(filepath)
                ? await ReadFileToObjectAsync(filepath)
                : [];

            obj[JsonPropertyName] = property;

            if (File.Exists(filepath))
                File.Delete(filepath);

            await using var stream = File.OpenWrite(filepath);
            JsonSerializer.Serialize(stream, obj, JsonSerializerOptions);
            stream.Write("\n"u8);
        }
    }

    private static async Task<JsonObject> ReadFileToObjectAsync(string filepath)
    {
        var bytes = await File.ReadAllBytesAsync(filepath);
        return (JsonObject)JsonNode.Parse(bytes)!;
    }

    private DirectoryInfo GetPatchDirectory()
        => _options.GetDirectory(ParentDirectory)
            .CreateSubdirectory("patches")
            .CreateSubdirectory("data");

    private static string GetDataFilePath(string parentPath, int patchId)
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

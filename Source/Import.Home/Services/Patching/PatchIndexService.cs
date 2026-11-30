// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchIndexService.cs, is part of Jitendex.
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
using Jitendex.Data;
using Jitendex.Data.Home;

namespace Jitendex.Import.Home.Services.Patching;

internal abstract class PatchIndexService<TPatchRow> : IServiceUnit
{
    private readonly HomeContext _context;
    private readonly ServiceOptions _options;
    private readonly Table<TPatchRow> _table;

    protected PatchIndexService(HomeContext context, ServiceOptions options, Table<TPatchRow> table)
    {
        _context = context;
        _options = options;
        _table = table;
    }

    public async Task ImportAsync()
    {
        var indexPath = GetIndexFilePath();
        await using var stream = File.OpenRead(indexPath);
        var metadataDictionary = await JsonSerializer.DeserializeAsync<Dictionary<int, PatchMetadata>>(stream) ?? [];

        var rowsBuilder = ImmutableArray.CreateBuilder<TPatchRow>(metadataDictionary.Count);

        foreach (var (patchId, metadata) in metadataDictionary)
            rowsBuilder.Add(MakePatchRow(patchId, metadata));

        var rows = rowsBuilder.MoveToImmutable();
        _table.InsertItems(_context, rows);
    }

    public async Task ExportAsync()
    {
        var index = LoadDatabaseIndex();
        var metadataPath = GetIndexFilePath();
        await using var stream = new FileStream(metadataPath, FileMode.Create, FileAccess.Write);
        await JsonSerializer.SerializeAsync(stream, index, JsonSerializerOptions);
        stream.Write("\n"u8);
    }

    protected abstract TPatchRow MakePatchRow(int patchId, PatchMetadata metadata);
    protected abstract Dictionary<int, PatchMetadata> LoadDatabaseIndex();
    protected abstract DataDirectory ParentDirectory { get; }

    private string GetIndexFilePath()
        => Path.Join
        (
            _options.GetDirectory(ParentDirectory).CreateSubdirectory("patches").FullName,
            "index.json"
        );

    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        WriteIndented = true,
        IndentSize = 4,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    protected sealed record PatchMetadata
    (
        int SequenceId,
        DateOnly SequenceDate,
        DateTime CreatedAt,
        int AuthorId,
        string AuthorComment,
        int? PreviousPatchId
    );
}

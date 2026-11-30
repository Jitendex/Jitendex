// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchRecallService.cs, is part of Jitendex.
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

using Jitendex.Data;
using Jitendex.Data.Home;
using Jitendex.Data.Home.Entities.JMdict;

namespace Jitendex.Import.Home.Services.Patching;

internal abstract class PatchRecallService<TPatchRecallRow> : IServiceUnit
{
    private readonly HomeContext _context;
    private readonly ServiceOptions _options;
    private readonly Table<TPatchRecallRow> _table;

    protected PatchRecallService(HomeContext context, ServiceOptions options, Table<TPatchRecallRow> table)
    {
        _context = context;
        _options = options;
        _table = table;
    }

    public async Task ImportAsync()
    {
        var filePath = GetTsvFilePath();
        using var reader = File.OpenText(filePath);
        var rows = new List<TPatchRecallRow>();

        while (await reader.ReadLineAsync() is string line)
        {
            if (line.StartsWith('#'))
                continue;
            var split = line.Split('\t');
            var row = NewRecallRow
            (
                patchId: int.Parse(split[2]),
                recallerId: int.Parse(split[1]),
                createdAt: DateTime.Parse(split[0])
            );
            rows.Add(row);
        }

        _table.InsertItems(_context, rows);
    }

    public async Task ExportAsync()
    {
        var recalls = LoadDatabaseRecalls();

        var filePath = GetTsvFilePath();
        await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await using var writer = new StreamWriter(stream);

        writer.WriteLine(TsvHeader);
        foreach (var x in recalls)
            writer.WriteLine($"{x.CreatedAt:o}\t{x.RecallerId}\t{x.PatchId}");
    }

    protected sealed record RecallData(int PatchId, int RecallerId, DateTime CreatedAt);
    protected abstract DataDirectory ParentDirectory { get; }
    protected abstract TPatchRecallRow NewRecallRow(int patchId, int recallerId, DateTime createdAt);
    protected abstract IEnumerable<RecallData> LoadDatabaseRecalls();

    // TODO: Replace with interface names?
    private const string TsvHeader
        = $"# {nameof(JMdictPatchRecall.CreatedAt)}\t{nameof(JMdictPatchRecall.RecallerId)}\t{nameof(JMdictPatchRecall.PatchId)}";

    private string GetTsvFilePath()
        => Path.Join
        (
            _options.GetDirectory(ParentDirectory).CreateSubdirectory("patches").FullName,
            "recalls.tsv"
        );
}

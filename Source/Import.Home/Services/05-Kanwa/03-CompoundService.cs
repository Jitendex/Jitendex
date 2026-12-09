// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 03-CompoundService.cs, is part of Jitendex.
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

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Jitendex.Data.Home;
using Jitendex.Import.Home.TableRows;
using Jitendex.Import.Home.Tables.Kanwa;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Import.Home.Services.Kanwa;

internal sealed class CompoundService
(
    HomeContext context,
    ServiceOptions options,
    CompoundTable compoundTable,
    CompoundReadingTable readingTable
) :
    IServiceUnit
{
    public async Task ImportAsync()
    {
        var filePath = GetJsonFilePath();
        await using var stream = File.OpenRead(filePath);
        var data = await JsonSerializer.DeserializeAsync<Dictionary<string, string[]>>(stream, ReadOptions) ?? [];

        var compoundRows = data.Keys.Select(static k => new CompoundRow(k));
        compoundTable.InsertItems(context, compoundRows);

        var compoundToId = context.Compounds
            .Select(static c => new { Key = c.Text, Value = c.Id })
            .ToDictionary(static x => x.Key, x => x.Value);

        var readingRows = new List<CompoundReadingRow>();

        foreach (var (compound, readings) in data)
        {
            var id = compoundToId[compound];
            foreach (var reading in readings)
                readingRows.Add(new(id, reading));
        }

        readingTable.InsertItems(context, readingRows);
    }

    public async Task ExportAsync()
    {
        var dictionary = context.Compounds
            .AsNoTracking()
            .Include(static c => c.Readings)
            .AsEnumerable()
            .OrderBy(static x => x.Text, StringComparer)
            .ToDictionary
            (
                keySelector: static compound => compound.Text,
                elementSelector: static compound => compound.Readings
                    .Select(static r => r.Text)
                    .ToList()
            );

        var filePath = GetJsonFilePath();
        await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await JsonSerializer.SerializeAsync(stream, dictionary, WriteOptions);
    }

    private string GetJsonFilePath()
        => Path.Join
        (
            options.GetDirectory(DataDirectory.Kanwa).FullName,
            "compounds.json"
        );

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        IndentSize = 4,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly StringComparer StringComparer =
        StringComparer.Create(new CultureInfo("ja-JP"), CompareOptions.NumericOrdering);
}

// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 02-TatoebaPatchRevisionService.cs, is part of Jitendex.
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

using System.Text.Json;
using System.Text.Json.Nodes;
using Jitendex.Data.Home;
using Jitendex.Import.Home.Services.Patching;
using Jitendex.Import.Home.TableRows;
using Jitendex.Import.Home.Tables.Tatoeba;

namespace Jitendex.Import.Home.Services.Tatoeba;

internal sealed class TatoebaPatchRevisionService : PatchDataService<TatoebaPatchRevisionRow>
{
    private readonly HomeContext _context;

    public TatoebaPatchRevisionService
    (
        HomeContext context,
        ServiceOptions options,
        TatoebaPatchRevisionTable table
    )
        : base(context, options, table)
    {
        _context = context;
    }

    protected override DataDirectory ParentDirectory
        => DataDirectory.Tatoeba;

    protected override string JsonPropertyName
        => "revision";

    protected override IEnumerable<TatoebaPatchRevisionRow> GetRows(int patchId, JsonNode? property)
    {
        yield return new(patchId, JsonSerializer.SerializeToUtf8Bytes(property));
    }

    protected override IEnumerable<(int PatchId, JsonNode? Property)> LoadDatabasePatchProperties()
    {
        var query = _context.TatoebaPatches
            .OrderBy(static x => x.Id)
            .Where(static x => x.Revision != null)
            .Select(static x => new
            {
                PatchId = x.Id,
                Revision = x.Revision!.JsonDiff
            });

        foreach (var x in query)
        {
            var node = JsonNode.Parse(x.Revision);
            yield return (x.PatchId, node);
        }
    }
}

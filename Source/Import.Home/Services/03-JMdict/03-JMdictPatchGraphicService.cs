// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 03-JMdictPatchGraphicService.cs, is part of Jitendex.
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

using System.Text.Json.Nodes;
using Jitendex.Data.Home;
using Jitendex.Data.Home.Entities.JMdict;
using Jitendex.Import.Home.Services.Patching;
using Jitendex.Import.Home.TableRows;
using Jitendex.Import.Home.Tables.JMdict;

namespace Jitendex.Import.Home.Services.JMdict;

internal sealed class JMdictPatchGraphicService : PatchDataService<JMdictPatchGraphicRow>
{
    private readonly HomeContext _context;

    public JMdictPatchGraphicService
    (
        HomeContext context,
        ServiceOptions options,
        JMdictPatchGraphicTable table
    )
        : base(context, options, table)
    {
        _context = context;
    }

    protected override DataDirectory ParentDirectory
        => DataDirectory.JMdict;

    protected override string JsonPropertyName
        => "graphics";

    protected override IEnumerable<JMdictPatchGraphicRow> GetRows(int patchId, JsonNode? property)
    {
        var graphics = (JsonArray)property!;
        int i = 0;
        foreach (var graphicNode in graphics)
        {
            var graphic = (JsonObject)graphicNode!;
            yield return new
            (
                patchId,
                Order: i++,
                Operation: (int)Enum.Parse(typeof(PatchGraphicOperation), (string)graphic["op"]!, ignoreCase: true),
                SenseOrder: (int)graphic["sense"]!,
                GraphicId: (int)graphic["id"]!
            );
        }
    }

    protected override IEnumerable<(int PatchId, JsonNode? Property)> LoadDatabasePatchProperties()
    {
        var query = _context.JMdictPatches
            .OrderBy(static x => x.Id)
            .Where(static x => x.Graphics.Any())
            .Select(static x => new
            {
                PatchId = x.Id,
                Graphics = x.Graphics
                    .OrderBy(static g => g.Order)
                    .Select(static g => new
                    {
                        g.Operation,
                        g.SenseOrder,
                        g.GraphicId,
                    })
            });

        foreach (var x in query)
        {
            var graphics = new JsonArray();

            foreach (var graphic in x.Graphics)
            {
                graphics.Add(new JsonObject()
                {
                    ["op"] = graphic.Operation.ToString().ToLower(),
                    ["sense"] = graphic.SenseOrder,
                    ["id"] = graphic.GraphicId,
                });
            }

            yield return (x.PatchId, graphics);
        }
    }
}

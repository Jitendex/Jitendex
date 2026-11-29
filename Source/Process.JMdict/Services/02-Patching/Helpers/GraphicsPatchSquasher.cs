// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, GraphicsPatchSquasher.cs, is part of Jitendex.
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

using Jitendex.Data.Home.Entities.JMdict;
using Jitendex.Dto.JMdict;
using Jitendex.Process.Patching;
using Microsoft.Extensions.Logging;

namespace Jitendex.Process.JMdict.Services.Patching.Helpers;

internal sealed partial class GraphicsPatchSquasher(ILogger<GraphicsPatchSquasher> logger)
{
    private const string ErrorMessage =
        $"Enum type {nameof(PatchGraphicOperation)} is only expected to have {nameof(PatchGraphicOperation.Add)} and {nameof(PatchGraphicOperation.Remove)} operations.";

    public ImmutableArray<GraphicData>? SquashGraphics(ImmutableArray<JMdictPatchData> patches, RevisionData<SequenceDto> revisionData)
    {
        var senseToGraphicIds = new Dictionary<int, List<int>>();
        var count = 0;

        foreach (var patch in patches)
        {
            foreach (var g in patch.Graphics)
            {
                if (!senseToGraphicIds.TryGetValue(g.SenseOrder, out var ids))
                {
                    ids = [];
                    senseToGraphicIds.Add(g.SenseOrder, ids);
                }
                switch (g.Operation)
                {
                    case PatchGraphicOperation.Add:
                        count++;
                        ids.Add(g.GraphicId);
                        break;
                    case PatchGraphicOperation.Remove:
                        count--;
                        ids.Remove(g.GraphicId);
                        break;
                    default:
                        throw new InvalidDataException(ErrorMessage);
                }
            }
        }

        var senseCount = revisionData.PatchedSequence.Entry?.Senses.Count ?? 0;
        var graphics = ImmutableArray.CreateBuilder<GraphicData>(count);

        foreach (var (senseOrder, graphicIds) in senseToGraphicIds)
        {
            if (senseOrder >= senseCount)
            {
                LogGraphicError(patches[^1].Id, senseOrder + 1, patches[^1].SequenceId);
                return null;
            }
            foreach (var graphicId in graphicIds)
            {
                graphics.Add(new(PatchGraphicOperation.Add, senseOrder, graphicId));
            }
        }

        return graphics.MoveToImmutable();
    }

    [LoggerMessage(LogLevel.Warning,
    "Patch #{Id} targets sense #{SenseNumber} that does not exist in sequence #{SequenceId}.")]
    partial void LogGraphicError(int id, int senseNumber, int sequenceId);
}

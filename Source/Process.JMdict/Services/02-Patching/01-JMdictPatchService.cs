// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 01-JMdictPatchService.cs, is part of Jitendex.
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
using Jitendex.Data.JMdict;
using Jitendex.Data.JMdict.Mappers;
using Jitendex.Dto.JMdict;
using Jitendex.Process.JMdict.Services.Patching.Helpers;
using Jitendex.Process.Patching;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Process.JMdict.Services.Patching;

internal class JMdictPatchService
(
    JMdictForkContext forkContext,
    JMdictPatchDateChecker dateChecker,
    JMdictPatchGatherer patchGatherer,
    JMdictRevisionSquasher revisionSquasher,
    GraphicsPatchSquasher graphicsSquasher,
    JMdictPatchRebaser patchRebaser
)
    : PatchService<JMdictPatchData, SequenceDto>(dateChecker, patchGatherer, revisionSquasher, patchRebaser)
{
    protected override JMdictPatchData? GetNormalizedPatch(ImmutableArray<JMdictPatchData> patches, RevisionData<SequenceDto> revisionData)
    {
        var patchedSenseCount = revisionData.PatchedSequence.Entry?.Senses.Count ?? 0;

        if (graphicsSquasher.SquashGraphics(patches, patchedSenseCount) is not {} graphics)
            return null;

        var finalPatch = patches[^1];

        return new JMdictPatchData
        (
            Id: finalPatch.Id,
            SequenceId: finalPatch.SequenceId,
            Date: finalPatch.Date,
            PreviousPatchId: null,
            Revision: revisionData.RevisionBytes is not []
                ? revisionData.RevisionBytes
                : null,
            Graphics: graphics
        );
    }

    protected override void WritePatch(JMdictPatchData patch, RevisionData<SequenceDto> revisionData)
    {
        WriteRevision(patch, revisionData);
        WriteGraphics(patch);
    }

    protected override void SaveChanges()
    {
        forkContext.SaveChanges();
    }

    private void WriteRevision(JMdictPatchData patch, RevisionData<SequenceDto> revisionData)
    {
        var sequence = revisionData.PatchedSequence;
        var patchedEntry = sequence.Entry?.ToEntry(patch.SequenceId);

        forkContext.Entries
            .Where(e => e.Id == patch.SequenceId)
            .ExecuteDelete();

        var seq = forkContext.Sequences
            .Where(s => s.Id == patch.SequenceId)
            .First();

        seq.Entry = patchedEntry;

        seq.Patch = new()
        {
            SequenceId = patch.SequenceId,
            PatchId = patch.Id,
        };
    }

    private void WriteGraphics(JMdictPatchData patch)
    {
        int i = 0;
        foreach (var graphic in patch.Graphics)
        {
            // All of the "remove" operations should have been
            // squashed in the patch squasher.
            if (graphic.Operation is not PatchGraphicOperation.Add)
                throw new InvalidDataException();

            forkContext.SenseGraphics.Add(new()
            {
                EntryId = patch.SequenceId,
                Order = i++,
                SenseOrder = graphic.SenseOrder,
                GraphicId = graphic.GraphicId,
            });
        }
    }
}

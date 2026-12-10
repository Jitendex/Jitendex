// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 01-TatoebaPatchService.cs, is part of Jitendex.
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

using Jitendex.Data.Tatoeba;
using Jitendex.Data.Tatoeba.Mappers;
using Jitendex.Dto.Tatoeba;
using Jitendex.Process.Tatoeba.Services.Patching.Helpers;
using Jitendex.Process.Patching;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Process.Tatoeba.Services.Patching;

internal class TatoebaPatchService
(
    TatoebaForkContext forkContext,
    TatoebaPatchDateChecker dateChecker,
    TatoebaPatchGatherer patchGatherer,
    TatoebaRevisionSquasher revisionSquasher,
    TatoebaPatchRebaser patchRebaser
)
    : PatchService<TatoebaPatchData, SequenceDto>(dateChecker, patchGatherer, revisionSquasher, patchRebaser)
{
    protected override TatoebaPatchData? GetNormalizedPatch(ImmutableArray<TatoebaPatchData> patches, RevisionData<SequenceDto> revisionData)
    {
        var finalPatch = patches[^1];

        return new TatoebaPatchData
        (
            Id: finalPatch.Id,
            SequenceId: finalPatch.SequenceId,
            Date: finalPatch.Date,
            PreviousPatchId: null,
            Revision: revisionData.RevisionBytes
        );
    }

    protected override void WritePatch(TatoebaPatchData patch, RevisionData<SequenceDto> revisionData)
    {
        var sequence = revisionData.PatchedSequence;
        var patchedExample = sequence.Example?.ToExample(patch.SequenceId);

        forkContext.Examples
            .Where(e => e.Id == patch.SequenceId)
            .ExecuteDelete();

        var seq = forkContext.Sequences
            .Where(s => s.Id == patch.SequenceId)
            .First();

        seq.Example = patchedExample;

        seq.Patch = new()
        {
            SequenceId = patch.SequenceId,
            PatchId = patch.Id,
        };
    }

    protected override void SaveChanges()
    {
        forkContext.SaveChanges();
    }
}

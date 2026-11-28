// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchService.cs, is part of Jitendex.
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

namespace Jitendex.Process.Patching;

public abstract class PatchService<TPatchData, TSequenceDto>
(
    PatchDateChecker dateChecker,
    PatchGatherer<TPatchData> patchGatherer,
    RevisionSquasher<TPatchData, TSequenceDto> revisionSquasher,
    PatchRebaser<TPatchData> patchRebaser
)
    where TPatchData : class, IPatchData
    where TSequenceDto : class
{
    private const string emptyPatchesErrorMessage
        = $"All collections enumerated by `{nameof(patchGatherer)}` are expected to have at least one item.";

    public void Write()
    {
        foreach (var patches in patchGatherer.EnumeratePatchSequences())
        {
            if (patches.Length == 0)
                throw new InvalidOperationException(emptyPatchesErrorMessage);

            // Do this even if there's only one patch, because it also validates the patch.
            if (revisionSquasher.SquashRevisions(patches) is not byte[] revision)
                continue;

            if (GetNormalizedPatch(patches, revision) is not TPatchData normalizedPatch)
                continue;

            // Check if patch is outdated and needs to be reapproved.
            if (dateChecker.CheckPatchDate(patches[0]) is DateOnly newPatchDate)
            {
                patchRebaser.Write(normalizedPatch, newPatchDate);
                continue;
            }

            WritePatch(normalizedPatch);
        }
    }

    protected abstract TPatchData? GetNormalizedPatch(ImmutableArray<TPatchData> patches, byte[] revision);
    protected abstract void WritePatch(TPatchData patch);
}

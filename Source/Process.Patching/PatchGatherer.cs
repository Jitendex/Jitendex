// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchGatherer.cs, is part of Jitendex.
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

using Jitendex.Data.Home;

namespace Jitendex.Process.Patching;

public abstract class PatchGatherer<TPatchData>(HomeContext context) where TPatchData : class, IPatchData
{
    public IEnumerable<ImmutableArray<TPatchData>> EnumeratePatchSequences()
    {
        var approvals = QueryApprovalData(context);
        var seenSequenceIds = new HashSet<int>();

        foreach (var approval in approvals)
        {
            var patch = QueryPatch(context, approval.PatchId);
            var sequenceId = patch.SequenceId;

            if (!seenSequenceIds.Add(sequenceId))
                continue;

            var recalledAt = QueryLatestRecall(context, approval.PatchId);
            if (recalledAt.HasValue && approval.CreatedAt <= recalledAt.Value)
                continue;

            var stack = new Stack<TPatchData>();
            while (patch is not null)
            {
                stack.Push(patch);
                patch = patch.PreviousPatchId.HasValue
                    ? QueryPatch(context, patch.PreviousPatchId.Value)
                    : null;
            }

            yield return StackToArray(stack);
        }
    }

    private static ImmutableArray<TPatchData> StackToArray(Stack<TPatchData> stack)
    {
        var builder = ImmutableArray.CreateBuilder<TPatchData>(stack.Count);
        while (stack.TryPop(out var patch))
            builder.Add(patch);
        return builder.MoveToImmutable();
    }

    protected readonly record struct ApprovalData(int PatchId, DateTime CreatedAt);

    protected abstract Func<HomeContext, int, TPatchData> QueryPatch { get; }
    protected abstract Func<HomeContext, int, DateTime?> QueryLatestRecall { get; }
    protected abstract Func<HomeContext, IQueryable<ApprovalData>> QueryApprovalData { get; }
}

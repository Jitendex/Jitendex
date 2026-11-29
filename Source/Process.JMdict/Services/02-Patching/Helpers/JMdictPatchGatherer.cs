// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, JMdictPatchGatherer.cs, is part of Jitendex.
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
using Jitendex.Process.Patching;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Process.JMdict.Services.Patching.Helpers;

internal sealed class JMdictPatchGatherer(HomeContext context) : PatchGatherer<JMdictPatchData>
{
    protected override IEnumerable<ApprovalData> QueryApprovalData()
        => ApprovalsQuery(context);

    protected override JMdictPatchData QueryPatch(int patchId)
        => PatchQuery(context, patchId);

    protected override DateTime? QueryLatestRecall(int patchId)
        => LatestRecallQuery(context, patchId);

    private static readonly Func<HomeContext, IEnumerable<ApprovalData>> ApprovalsQuery
        = EF.CompileQuery(
            static (HomeContext ctx) =>
                ctx.JMdictPatchApprovals
                    .OrderByDescending(static a => a.CreatedAt)
                    .Select(static a => new ApprovalData
                    (
                        a.PatchId,
                        a.CreatedAt
                    )));

    private static readonly Func<HomeContext, int, JMdictPatchData> PatchQuery
        = EF.CompileQuery(
            static (HomeContext ctx, int patchId) =>
                ctx.JMdictPatches
                    .AsSplitQuery()
                    .Where(p => p.Id == patchId)
                    .Select(static p => new JMdictPatchData
                    (
                        p.Id,
                        p.SequenceId,
                        p.SequenceDate,
                        p.PreviousPatchId,
                        Revision: p.Revision != null
                            ? p.Revision.JsonDiff
                            : null,
                        Graphics: p.Graphics
                            .OrderBy(static g => g.Order)
                            .Select(static g => new GraphicData(g.Operation, g.SenseOrder, g.GraphicId))
                            .ToImmutableArray()
                    ))
                    .First());

    private static readonly Func<HomeContext, int, DateTime?> LatestRecallQuery
        = EF.CompileQuery(
            static (HomeContext ctx, int patchId) =>
                ctx.JMdictPatchRecalls
                    .Where(r => r.PatchId == patchId)
                    .Max(r => (DateTime?)r.CreatedAt));
}

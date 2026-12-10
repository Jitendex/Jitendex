// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, TatoebaPatchGatherer.cs, is part of Jitendex.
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

namespace Jitendex.Process.Tatoeba.Services.Patching.Helpers;

internal sealed class TatoebaPatchGatherer(HomeContext context) : PatchGatherer<TatoebaPatchData>
{
    protected override IEnumerable<ApprovalData> QueryApprovalData()
        => ApprovalsQuery(context);

    protected override TatoebaPatchData QueryPatch(int patchId)
        => PatchQuery(context, patchId);

    protected override DateTime? QueryLatestRecall(int patchId)
        => LatestRecallQuery(context, patchId);

    private static readonly Func<HomeContext, IEnumerable<ApprovalData>> ApprovalsQuery
        = EF.CompileQuery(
            static (HomeContext ctx) =>
                ctx.TatoebaPatchApprovals
                    .OrderByDescending(static a => a.CreatedAt)
                    .Select(static a => new ApprovalData
                    (
                        a.PatchId,
                        a.CreatedAt
                    )));

    private static readonly Func<HomeContext, int, TatoebaPatchData> PatchQuery
        = EF.CompileQuery(
            static (HomeContext ctx, int patchId) =>
                ctx.TatoebaPatches
                    .Where(p => p.Id == patchId)
                    .Select(static p => new TatoebaPatchData
                    (
                        p.Id,
                        p.SequenceId,
                        p.SequenceDate,
                        p.PreviousPatchId,
                        Revision: p.Revision != null
                            ? p.Revision.JsonDiff
                            : null
                    ))
                    .First());

    private static readonly Func<HomeContext, int, DateTime?> LatestRecallQuery
        = EF.CompileQuery(
            static (HomeContext ctx, int patchId) =>
                ctx.TatoebaPatchRecalls
                    .Where(r => r.PatchId == patchId)
                    .Max(r => (DateTime?)r.CreatedAt));
}

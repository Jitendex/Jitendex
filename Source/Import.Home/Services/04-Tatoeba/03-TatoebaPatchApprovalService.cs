// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 03-TatoebaPatchApprovalService.cs, is part of Jitendex.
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
using Jitendex.Import.Home.Services.Patching;
using Jitendex.Import.Home.TableRows;
using Jitendex.Import.Home.Tables.Tatoeba;

namespace Jitendex.Import.Home.Services.Tatoeba;

internal sealed class TatoebaPatchApprovalService : PatchReviewService<TatoebaPatchApprovalRow>
{
    private readonly HomeContext _context;

    public TatoebaPatchApprovalService
    (
        HomeContext context,
        ServiceOptions options,
        TatoebaPatchApprovalTable table
    )
        : base(context, options, table)
    {
        _context = context;
    }

    protected override string TsvFilename
        => "approvals.tsv";

    protected override DataDirectory ParentDirectory
        => DataDirectory.Tatoeba;

    protected override TatoebaPatchApprovalRow NewReviewRow(int patchId, int reviewerId, DateTime createdAt)
        => new(patchId, reviewerId, createdAt);

    protected override IEnumerable<ReviewData> LoadDatabaseReviewData()
        => _context.TatoebaPatchApprovals
            .OrderBy(static x => x.CreatedAt)
            .Select(static x => new ReviewData
            (
                x.PatchId,
                x.ApproverId,
                x.CreatedAt
            ));
}

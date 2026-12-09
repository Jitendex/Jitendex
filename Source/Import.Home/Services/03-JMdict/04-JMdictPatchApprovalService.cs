// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 04-JMdictPatchApprovalService.cs, is part of Jitendex.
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
using Jitendex.Import.Home.Tables.JMdict;

namespace Jitendex.Import.Home.Services.JMdict;

internal sealed class JMdictPatchApprovalService : PatchApprovalService<JMdictPatchApprovalRow>
{
    private readonly HomeContext _context;

    public JMdictPatchApprovalService
    (
        HomeContext context,
        ServiceOptions options,
        JMdictPatchApprovalTable table
    )
        : base(context, options, table)
    {
        _context = context;
    }

    protected override DataDirectory ParentDirectory
        => DataDirectory.JMdict;

    protected override JMdictPatchApprovalRow NewApprovalRow(int patchId, int approverId, DateTime createdAt)
        => new(patchId, approverId, createdAt);

    protected override IEnumerable<ApprovalData> LoadDatabaseApprovals()
        => _context.JMdictPatchApprovals
            .OrderBy(static x => x.CreatedAt)
            .Select(static x => new ApprovalData
            (
                x.PatchId,
                x.ApproverId,
                x.CreatedAt
            ));
}

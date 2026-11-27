// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, User.cs, is part of Jitendex.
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

using System.ComponentModel.DataAnnotations.Schema;
using Jitendex.Data.Home.Entities.JMdict;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Data.Home.Entities.Attribution;

[Table(nameof(User))]
[PrimaryKey(nameof(Id))]
public sealed class User
{
    public required int Id { get; init; }
    public required string Name { get; init; }

    [InverseProperty(nameof(JMdictPatch.Author))]
    public ICollection<JMdictPatch> AuthoredJMdictPatches { get; init; } = [];

    [InverseProperty(nameof(JMdictPatchApproval.Approver))]
    public ICollection<JMdictPatchApproval> ApprovedJMdictPatches { get; init; } = [];

    [InverseProperty(nameof(JMdictPatchRecall.Recaller))]
    public ICollection<JMdictPatchRecall> RecalledJMdictPatches { get; init; } = [];
}

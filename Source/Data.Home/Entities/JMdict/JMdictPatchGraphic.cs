// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, JMdictPatchGraphic.cs, is part of Jitendex.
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
using Jitendex.Data.Home.Entities.Imagery;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Data.Home.Entities.JMdict;

[Table(nameof(JMdictPatchGraphic))]
[PrimaryKey(nameof(PatchId), nameof(Order))]
public sealed class JMdictPatchGraphic
{
    public required int PatchId { get; init; }
    public required int Order { get; init; }

    public required PatchGraphicOperation Operation { get; set; }
    public required int SenseOrder { get; set; }
    public required int GraphicId { get; set; }

    [ForeignKey(nameof(PatchId))]
    public JMdictPatch Patch { get; init; } = null!;

    [ForeignKey(nameof(GraphicId))]
    public Graphic Graphic { get; set; } = null!;
}

public enum PatchGraphicOperation
{
    Add,
    Remove,
}

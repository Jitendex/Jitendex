// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, TatoebaRows.cs, is part of Jitendex.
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

namespace Jitendex.Import.Home.TableRows;

internal sealed record TatoebaPatchRow
(
    int Id,
    int SequenceId,
    DateOnly SequenceDate,
    DateTime CreatedAt,
    int AuthorId,
    string AuthorComment,
    int? PreviousPatchId
);

internal sealed record TatoebaPatchRevisionRow
(
    int PatchId,
    byte[] JsonDiff
);

internal sealed record TatoebaPatchApprovalRow
(
    int PatchId,
    int ApproverId,
    DateTime CreatedAt
);

internal sealed record TatoebaPatchRecallRow
(
    int PatchId,
    int RecallerId,
    DateTime CreatedAt
);

internal sealed record ExampleRow
(
    int Id
);

internal sealed record ExampleFuriganaRow
(
    int ExampleId,
    int Order,
    string BaseText,
    string? RubyText
);

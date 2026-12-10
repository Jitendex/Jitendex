// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, TatoebaPatchDateChecker.cs, is part of Jitendex.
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
using Jitendex.Process.Patching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Jitendex.Process.Tatoeba.Services.Patching.Helpers;

internal sealed class TatoebaPatchDateChecker
(
    ILogger<TatoebaPatchDateChecker> logger,
    TatoebaContext context
)
    : PatchDateChecker(logger)
{
    protected override SequenceDates? QueryLatestRevisionDate(int sequenceId)
        => LatestRevisionDateQuery(context, sequenceId);

    private static readonly Func<TatoebaContext, int, SequenceDates?> LatestRevisionDateQuery
        = EF.CompileQuery(
            static (TatoebaContext ctx, int sequenceId) =>
                ctx.Sequences
                    .AsSplitQuery()
                    .Where(s => s.Id == sequenceId)
                    .Select(static s => new SequenceDates
                    (
                        s.OriginFile.Date,
                        s.Revisions
                            .Select(static r => r.FileHeader.Date)
                            .ToArray()
                    ))
                    .FirstOrDefault());
}

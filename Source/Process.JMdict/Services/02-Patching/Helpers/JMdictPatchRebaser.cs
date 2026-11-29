// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, JMdictPatchRebaser.cs, is part of Jitendex.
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
using Jitendex.Data.Home.Entities.Attribution;
using Jitendex.Data.Home.Entities.JMdict;
using Jitendex.Process.Patching;
using Microsoft.EntityFrameworkCore;

namespace Jitendex.Process.JMdict.Services.Patching.Helpers;

internal sealed class JMdictPatchRebaser : PatchRebaser<JMdictPatchData>
{
    private readonly HomeContext _context;

    public JMdictPatchRebaser(HomeContext context) : base(context)
    {
        _context = context;
    }

    protected override bool QueryAnyExistingPatches(int sequenceId, DateOnly sequenceDate, int authorId)
        => AnyExistingPatchesQuery(_context, sequenceId, sequenceDate, authorId);

    private static readonly Func<HomeContext, int, DateOnly, int, bool> AnyExistingPatchesQuery
        = EF.CompileQuery(
            static (HomeContext ctx, int sequenceId, DateOnly sequenceDate, int authorId) =>
                ctx.JMdictPatches
                    .Where(p => p.SequenceId == sequenceId)
                    .Where(p => p.SequenceDate == sequenceDate)
                    .Where(p => p.AuthorId == authorId)
                    .Any());

    protected override void CreateAndAddNewPatch(JMdictPatchData patchData, DateOnly newDate, User author, string comment)
    {
        var patch = new JMdictPatch()
        {
            Id = default,
            SequenceId = patchData.SequenceId,
            SequenceDate = newDate,
            CreatedAt = DateTime.UtcNow,
            AuthorId = author.Id,
            AuthorComment = comment,
            PreviousPatchId = null,
            Author = author,
        };

        if (patchData.Revision is not null)
        {
            patch.Revision = new JMdictPatchRevision()
            {
                PatchId = patch.Id,
                JsonDiff = patchData.Revision,
                Patch = patch,
            };
        }

        int i = 0;
        foreach (var graphic in patchData.Graphics)
        {
            patch.Graphics.Add(new JMdictPatchGraphic()
            {
                PatchId = patch.Id,
                Order = i++,
                Operation = graphic.Operation,
                SenseOrder = graphic.SenseOrder,
                GraphicId = graphic.GraphicId,
                Patch = patch,
            });
        }

        _context.JMdictPatches.Add(patch);
    }
}

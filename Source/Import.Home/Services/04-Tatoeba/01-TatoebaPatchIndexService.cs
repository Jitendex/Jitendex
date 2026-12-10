// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, 01-TatoebaPatchIndexService.cs, is part of Jitendex.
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

internal sealed class TatoebaPatchIndexService : PatchIndexService<TatoebaPatchRow>
{
    private readonly HomeContext _context;

    public TatoebaPatchIndexService
    (
        HomeContext context,
        ServiceOptions options,
        TatoebaPatchTable table
    )
        : base(context, options, table)
    {
        _context = context;
    }

    protected override DataDirectory ParentDirectory
        => DataDirectory.Tatoeba;

    protected override TatoebaPatchRow MakePatchRow(int patchId, PatchMetadata metadata)
        => new(patchId,
            metadata.SequenceId,
            metadata.SequenceDate,
            metadata.CreatedAt,
            metadata.AuthorId,
            metadata.AuthorComment,
            metadata.PreviousPatchId);

    protected override Dictionary<int, PatchMetadata> LoadDatabaseIndex()
        => _context.TatoebaPatches
            .OrderBy(static x => x.Id)
            .Select(static x => new
            {
                Key = x.Id,
                Value = new PatchMetadata
                (
                    x.SequenceId,
                    x.SequenceDate,
                    x.CreatedAt,
                    x.AuthorId,
                    x.AuthorComment,
                    x.PreviousPatchId
                )
            })
            .ToDictionary(static x => x.Key, static x => x.Value);
}

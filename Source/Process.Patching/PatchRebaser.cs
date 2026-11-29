// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, PatchRebaser.cs, is part of Jitendex.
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

namespace Jitendex.Process.Patching;

public abstract class PatchRebaser<TPatchData> where TPatchData : class, IPatchData
{
    private readonly HomeContext _context;

    protected PatchRebaser(HomeContext context)
    {
        _context = context;
    }

    public void Write(TPatchData patchData, DateOnly newDate)
    {
        var author = GetAutomatedUser();

        if (QueryAnyExistingPatches(patchData.SequenceId, newDate, author.Id))
            return;

        var comment = $"Rebasing patch #{patchData.Id} onto new sequence version from date {newDate:yyyy-MM-dd}.";

        CreateAndAddNewPatch(patchData, newDate, author, comment);
        _context.SaveChanges();
    }

    private User GetAutomatedUser()
    {
        const string userName = "PatchRebaser";

        var user = _context.Users
            .Where(static u => u.Name == userName)
            .FirstOrDefault();

        if (user is not null)
            return user;

        user = new User()
        {
            Id = default,
            Name = userName,
        };

        _context.Users.Add(user);

        return user;
    }

    protected abstract bool QueryAnyExistingPatches(int sequenceId, DateOnly sequenceDate, int authorId);
    protected abstract void CreateAndAddNewPatch(TPatchData patchData, DateOnly newDate, User author, string comment);
}

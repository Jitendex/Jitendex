// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, JMdictPatchStackSquasher.cs, is part of Jitendex.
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

using Jitendex.Data.JMdict;
using Jitendex.Data.JMdict.Mappers;
using Jitendex.Dto.JMdict;
using Jitendex.Process.Patching;
using Microsoft.Extensions.Logging;

namespace Jitendex.Process.JMdict.Services.Patching.Helpers;

internal sealed class JMdictPatchStackSquasher
(
    ILogger<JMdictPatchStackSquasher> logger,
    JMdictContext context
)
    : RevisionSquasher<JMdictPatchData, SequenceDto>(logger)
{
    protected override SequenceDto LoadSequence(int sequenceId)
        => SequenceLoader.LoadSequence(context, sequenceId);
}

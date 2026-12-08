// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, RevisionSquasher.cs, is part of Jitendex.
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

using System.Text.Encodings.Web;
using System.Text.Json;
using Jitendex.MinimalJsonDiff;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.Extensions.Logging;

namespace Jitendex.Process.Patching;

public abstract partial class RevisionSquasher<TPatchData, TSequenceDto>
(
    ILogger<RevisionSquasher<TPatchData, TSequenceDto>> logger
)
    where TPatchData : class, IPatchData
    where TSequenceDto : class
{
    public RevisionData<TSequenceDto>? SquashRevisions(ImmutableArray<TPatchData> patches)
    {
        var sequenceId = patches[0].SequenceId;
        var originalSequence = LoadSequence(sequenceId);
        var patchedSequence = LoadSequence(sequenceId);

        foreach (var patch in patches)
        {
            if (!ApplyRevisionPatch(patch, patchedSequence))
                return null;
        }

        var bytes = JsonDiffer.DiffToUtf8Bytes(originalSequence, patchedSequence, JsonSerializerOptions);

        return new()
        {
            OriginalSequence = originalSequence,
            PatchedSequence = patchedSequence,
            RevisionBytes = bytes is not [0x5B, 0x5D]
                ? bytes
                : null // Sequences are identical
        };
    }

    protected abstract TSequenceDto LoadSequence(int sequenceId);

    private bool ApplyRevisionPatch(TPatchData patch, TSequenceDto sequence)
    {
        var patchSuccess = true;

        if (patch.Revision is null)
            return patchSuccess;

        var patchDoc = JsonSerializer.Deserialize<JsonPatchDocument<TSequenceDto>>(patch.Revision);
        if (patchDoc is null)
        {
            LogDeserializationError(patch.Id);
            return false;
        }

        patchDoc.ApplyTo(sequence, logErrorAction: action =>
        {
            patchSuccess = false;
            LogRevisionError(patch.Id, action.ErrorMessage);
        });

        return patchSuccess;
    }

    private static readonly JsonSerializerOptions JsonSerializerOptions
        = new()
        {
            WriteIndented = true,
            IndentSize = 4,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

    [LoggerMessage(LogLevel.Warning,
    "Unable to apply revision from patch ID #{Id}: `{Message}`")]
    partial void LogRevisionError(int id, string message);

    [LoggerMessage(LogLevel.Error, "Unable to deserialize patch ID {Id}")]
    partial void LogDeserializationError(int id);
}

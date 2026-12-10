// Copyright (c) Stephen Kraus
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// This file, DocumentDatabase.cs, is part of Jitendex.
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
using Jitendex.Data.Tatoeba.Mappers;
using Jitendex.Import.Tatoeba.TableRows;
using Jitendex.Import.Tatoeba.Tables;
using Jitendex.MinimalJsonDiff;
using Microsoft.Extensions.Logging;

namespace Jitendex.Import.Tatoeba;

internal sealed class DocumentDatabase(ILogger<DocumentDatabase> logger, TatoebaContext context)
    : IDocumentDatabase<DateOnly, Document, DocumentDiff>
{
    private static readonly FileHeaderTable FileHeaderTable = new();
    private static readonly RevisionTable RevisionTable = new();
    private static readonly SequenceTable SequenceTable = new();
    private static readonly ExampleTable ExampleTable = new();
    private static readonly SegmentationTable SegmentationTable = new();
    private static readonly TokenTable TokenTable = new();

    public void EnsureCreated()
        => context.Database.EnsureCreated();

    public DateOnly? GetLastKey()
        => context.FileHeaders.Max(static x => (DateOnly?)x.Date);

    public void Initialize(Document document)
    {
        logger.LogInformation("Initializing database with data from {Date:yyyy-MM-dd}", document.ArchiveKey);

        context.RecreateDatabase();

        using var transaction = context.Database.BeginTransaction();

        FileHeaderTable.InsertItem(context, new(document.ArchiveKey));
        var fileHeaderId = (int)context.GetLastInsertRowId();
        SequenceTable.InsertItems(context, document.GetSequences(fileHeaderId));

        ExampleTable.InsertItems(context, document.Examples.Values);
        SegmentationTable.InsertItems(context, document.Segmentations.Values);
        TokenTable.InsertItems(context, document.Tokens.Values);

        transaction.Commit();
        context.ExecuteVacuum();
    }

    public void Update(DocumentDiff diff)
    {
        var sequenceIds = diff.SequenceIds();
        var prioritySequenceIds = diff.PrioritySequenceIds();

        logger.LogInformation("Updating {Count:N0} sequences with data from {Date:yyyy-MM-dd}", sequenceIds.Count, diff.ArchiveKey);

        using var transaction = context.Database.BeginTransaction();

        var aSequences = SequenceLoader.LoadSequences(context, sequenceIds);

        context.ExecuteDeferForeignKeysPragma();

        FileHeaderTable.InsertItem(context, new(diff.ArchiveKey));
        var fileHeaderId = (int)context.GetLastInsertRowId();
        SequenceTable.InsertOrIgnoreItems(context, diff.Upserts.GetSequences(fileHeaderId));

        ExampleTable.UpsertItems(context, diff.Upserts.Examples.Values);
        SegmentationTable.UpsertItems(context, diff.Upserts.Segmentations.Values);
        TokenTable.UpsertItems(context, diff.Upserts.Tokens.Values);

        TokenTable.DeleteItems(context, diff.Deletes.Tokens.Values);
        SegmentationTable.DeleteItems(context, diff.Deletes.Segmentations.Values);
        ExampleTable.DeleteItems(context, diff.Deletes.Examples.Values);

        var bSequences = SequenceLoader.LoadSequences(context, sequenceIds);
        var revisions = new List<RevisionRow>(aSequences.Count);

        foreach (var id in sequenceIds)
        {
            if (aSequences.TryGetValue(id, out var aSequence))
            {
                var bSequence = bSequences[id];
                var baDiff = JsonDiffer.DiffToUtf8Bytes(a: bSequence, b: aSequence);
                revisions.Add(new
                (
                    SequenceId: id,
                    FileHeaderId: fileHeaderId,
                    IsPriority: prioritySequenceIds.Contains(id),
                    DiffJson: baDiff
                ));
            }
        }

        RevisionTable.InsertItems(context, revisions);
        transaction.Commit();
    }
}

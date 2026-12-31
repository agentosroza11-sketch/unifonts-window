namespace KhmerWordAddIn.Interop;

/// <summary>
/// Wraps multi-step Word document edits in a single Word UndoRecord so one Ctrl+Z reverts the entire action.
/// </summary>
public sealed class UndoScope : IDisposable
{
    private readonly dynamic? _undoRecord;
    private bool _started;
    private bool _disposed;

    public UndoScope(dynamic? wordApplication, string recordName)
    {
        if (wordApplication == null) return;
        try
        {
            dynamic? record = wordApplication.UndoRecord;
            _undoRecord = record;
            if (record is not null && !(bool)record!.IsRecordingCustomRecord)
            {
                record!.StartCustomRecord(recordName);
                _started = true;
            }
        }
        catch
        {
            _started = false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_started && _undoRecord is { } record)
        {
            try
            {
                record.EndCustomRecord();
            }
            catch
            {
                // Ignore if document closed mid-operation
            }
        }
    }
}

using Nibbles.Core.Files;

namespace Nibbles.Core.Text;

/// <summary>A mark on a line (from zero) of a file.</summary>
public class LineMark(string path, int line)
{
    public string Path { get; internal set; } = path;

    public int Line { get; internal set; } = line;
}

/// <summary>Marks on files' lines, in the order they were made: what an open file's text carries to other lines
/// (<see cref="Carried"/>), what a file or folder moved or deleted does to them, and the event that tells which file's
/// marks changed. It knows nothing of text or of the window; the next kind of line mark is another <typeparamref name="T"/>.</summary>
public class LineMarks<T> where T : LineMark
{
    private readonly List<T> marks = [];

    /// <summary>Raised with a file's path, as written in its marks, after its marks were added, removed, moved or merged.</summary>
    public event Action<string>? Changed;

    /// <summary>Every mark, in the order made.</summary>
    public IReadOnlyList<T> All => marks;

    /// <summary>A file's marks, in the order made.</summary>
    public IReadOnlyList<T> In(string path) => [.. marks.Where(mark => Paths.Same(mark.Path, path))];

    /// <summary>The mark on a file's line, or null.</summary>
    public T? At(string path, int line) => marks.FirstOrDefault(mark => mark.Line == line && Paths.Same(mark.Path, path));

    /// <summary>Which of two marks on one line stays when they become one: true for <paramref name="older"/>. The older, unless
    /// a kind of mark says otherwise.</summary>
    protected virtual bool Keeps(T older, T newer) => true;

    /// <summary>Puts a mark at the end (the newest).</summary>
    protected void Add(T mark)
    {
        marks.Add(mark);
        Changed?.Invoke(mark.Path);
    }

    /// <summary>Takes a mark away.</summary>
    public bool Remove(T mark)
    {
        if (!marks.Remove(mark))
        {
            return false;
        }
        Changed?.Invoke(mark.Path);
        return true;
    }

    /// <summary>Takes every mark away, telling each file's.</summary>
    public void Clear()
    {
        List<string> paths = Distinct(marks.Select(mark => mark.Path));
        marks.Clear();
        Tell(paths);
    }

    /// <summary>The lines an edit of a file carried marks to. Two on one line become one, as <see cref="Keeps"/> says.</summary>
    public void Carried(string path, IEnumerable<(T Mark, int Line)> carried)
    {
        bool changed = false;
        foreach ((T mark, int line) in carried)
        {
            if (mark.Line != line)
            {
                mark.Line = line;
                changed = true;
            }
        }
        if (changed)
        {
            Merge(path);
            Changed?.Invoke(path);
        }
    }

    /// <summary>A file or a folder moved or renamed: its marks (and those of the files under it) go to the new path.</summary>
    public void Move(string from, string to)
    {
        List<string> told = [];
        foreach (T mark in marks)
        {
            if (Paths.Moved(mark.Path, from, to) is { } now)
            {
                told.Add(mark.Path);
                mark.Path = now;
                told.Add(now);
            }
        }
        Tell(Distinct(told));
    }

    /// <summary>A file or a folder gone: its marks (and those of the files under it) go.</summary>
    public void Drop(string path)
    {
        List<string> gone = Distinct(marks.Where(mark => Paths.Within(mark.Path, path)).Select(mark => mark.Path));
        marks.RemoveAll(mark => Paths.Within(mark.Path, path));
        Tell(gone);
    }

    /// <summary>Marks added by the kind of list that keeps them: after those there, a line with a mark already keeping it.</summary>
    protected bool Append(T mark)
    {
        if (At(mark.Path, mark.Line) is not null)
        {
            return false;
        }
        marks.Add(mark);
        return true;
    }

    /// <summary>Tells each file's marks changed.</summary>
    protected void Tell(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            Changed?.Invoke(path);
        }
    }

    /// <summary>Paths once each, the first spelling kept.</summary>
    protected static List<string> Distinct(IEnumerable<string> paths) => [.. paths.Distinct(Paths.Comparer)];

    private void Merge(string path)
    {
        foreach (IGrouping<int, T> line in marks.Where(mark => Paths.Same(mark.Path, path)).GroupBy(mark => mark.Line).ToList())
        {
            T kept = line.First();
            foreach (T other in line.Skip(1))
            {
                if (Keeps(kept, other))
                {
                    marks.Remove(other);
                }
                else
                {
                    marks.Remove(kept);
                    kept = other;
                }
            }
        }
    }
}

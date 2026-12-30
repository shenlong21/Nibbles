using Nibbles.Core.Files;

namespace Nibbles.Core.Text;

/// <summary>A place the caret was: its file, line and column, from 1.</summary>
public sealed record Place(string File, int Line, int Column);

/// <summary>Back and Forward. A jump, or a file left for another, puts the place left behind and forgets what was ahead;
/// Back puts the caret's place ahead. Moving the caret by keys or the mouse changes neither.</summary>
public sealed class PlaceHistory
{
    private const int Limit = 150;

    /// <summary>Two places in a file fewer lines apart than this are one.</summary>
    private const int NearLines = 4;

    private readonly List<(Place Place, bool Switched)> behind = [];
    private readonly List<Place> ahead = [];
    private readonly List<Place> edits = [];
    private int editCursor;

    public bool CanGoBack => behind.Count > 0;

    public bool CanGoForward => ahead.Count > 0;

    /// <summary>A jump left a place.</summary>
    public void Left(Place from)
    {
        Put(from, switched: false);
        ahead.Clear();
    }

    /// <summary>A file was left for another: it keeps one such place behind, where it was left last.</summary>
    public void Switched(Place from)
    {
        behind.RemoveAll(spot => spot.Switched && Paths.Same(spot.Place.File, from.File));
        Put(from, switched: true);
        ahead.Clear();
    }

    /// <summary>A file is at another path now: its places go with it, so that none names what may next be at the old one.</summary>
    public void Moved(string from, string to)
    {
        Place Follow(Place place) => Paths.Same(place.File, from) ? place with { File = to } : place;
        for (int i = 0; i < behind.Count; i++)
        {
            behind[i] = (Follow(behind[i].Place), behind[i].Switched);
        }
        for (int i = 0; i < ahead.Count; i++)
        {
            ahead[i] = Follow(ahead[i]);
        }
        for (int i = 0; i < edits.Count; i++)
        {
            edits[i] = Follow(edits[i]);
        }
    }

    /// <summary>Where Back goes from the caret's place, which goes ahead; null with nothing behind. A place whose file is
    /// gone is passed over, as is one where the caret already is.</summary>
    public Place? Back(Place? here, Func<string, bool> exists)
    {
        while (behind.Count > 0)
        {
            Place target = behind[^1].Place;
            behind.RemoveAt(behind.Count - 1);
            if (exists(target.File) && !Near(target, here))
            {
                if (here is not null)
                {
                    ahead.Add(here);
                }
                return target;
            }
        }
        return null;
    }

    /// <summary>Where Forward goes, as <see cref="Back"/> the other way.</summary>
    public Place? Forward(Place? here, Func<string, bool> exists)
    {
        while (ahead.Count > 0)
        {
            Place target = ahead[^1];
            ahead.RemoveAt(ahead.Count - 1);
            if (exists(target.File) && !Near(target, here))
            {
                if (here is not null)
                {
                    Put(here, switched: false);
                }
                return target;
            }
        }
        return null;
    }

    /// <summary>The text was changed at a place. Changes close together are one place; a new change starts
    /// <see cref="LastEdit"/> again from the latest.</summary>
    public void Edited(Place place)
    {
        if (edits.Count > 0 && Near(edits[^1], place))
        {
            edits[^1] = place;
        }
        else
        {
            edits.Add(place);
            if (edits.Count > Limit)
            {
                edits.RemoveAt(0);
            }
        }
        editCursor = edits.Count;
    }

    /// <summary>Where the text was last changed, then the change before it at each call, until another change is made. A
    /// place whose file is gone is forgotten, and one where the caret already is passed over. Null with none left.</summary>
    public Place? LastEdit(Place? here, Func<string, bool> exists)
    {
        while (editCursor > 0)
        {
            editCursor--;
            Place target = edits[editCursor];
            if (!exists(target.File))
            {
                edits.RemoveAt(editCursor);
                continue;
            }
            if (!Near(target, here))
            {
                return target;
            }
        }
        return null;
    }

    private void Put(Place place, bool switched)
    {
        if (behind.Count > 0 && Near(behind[^1].Place, place))
        {
            behind.RemoveAt(behind.Count - 1);
        }
        behind.Add((place, switched));
        if (behind.Count > Limit)
        {
            behind.RemoveAt(0);
        }
    }

    private static bool Near(Place place, Place? other) =>
        other is not null && Paths.Same(place.File, other.File) && Math.Abs(place.Line - other.Line) < NearLines;
}

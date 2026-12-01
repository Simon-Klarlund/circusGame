namespace CircusGame.Show
{
    /// <summary>What pressing E at the show shelf in the prep room does (see <see cref="ShowShelf.Plan"/>).</summary>
    public enum ShelfAction : byte
    {
        /// <summary>Nothing to do (hands hold something else, or the act is running).</summary>
        None,

        /// <summary>Put the pack in your hands on the shelf.</summary>
        Put,

        /// <summary>Take the last pack down into your empty hands, for example to sell it tonight.</summary>
        TakeDown,

        /// <summary>A performer in the prep room takes the next pack as the one for the show (and puts theirs back).</summary>
        ChooseForShow,

        /// <summary>The shelf is full.</summary>
        Full,

        /// <summary>The shelf is empty.</summary>
        Empty,

        /// <summary>The performer has smoked from their pack this show, so it can't be swapped any more.</summary>
        AlreadySmoked,
    }
}

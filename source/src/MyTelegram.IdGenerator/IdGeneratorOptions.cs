namespace MyTelegram.IdGenerator;

public class IdGeneratorOptions
{
    /// <summary>
    /// Segment size of the id types without a specific setting.
    /// </summary>
    public int DefaultSegmentSize { get; set; } = 100;

    public int MessageIdSegmentSize { get; set; } = 20;


    /// <summary>
    /// Pts and qts use adaptive segments: a crash loses the unused part of a segment, which clients see as a pts gap,
    /// so quiet boxes get small segments and busy boxes get large ones.
    /// Cross-process reallocation on QueryServer uses <see cref="HiLoIdGenerator.AllocateDirectAsync"/>.
    /// </summary>
    public int SequenceMinSegmentSize { get; set; } = 10;

    public int SequenceMaxSegmentSize { get; set; } = 1000;

    /// <summary>
    /// A segment used up faster than this doubles the next segment size.
    /// </summary>
    public TimeSpan SequenceSegmentGrowThreshold { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// A segment used for longer than this halves the next segment size.
    /// </summary>
    public TimeSpan SequenceSegmentShrinkThreshold { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Segments not used for this long give back their unused part and are removed from memory.
    /// </summary>
    public TimeSpan IdleSegmentLifetime { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan IdleSegmentCheckInterval { get; set; } = TimeSpan.FromMinutes(1);
}

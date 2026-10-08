using Xunit;

// Tool options popup: constructing a ToolbarWindow now builds extra DialSlider instances (for the
// popup, in addition to the ones already built for the style panel before this feature existed).
// Running [WpfFact] tests from different test classes in parallel - each on its own STA thread -
// can race inside WPF's pack-URI resource loader (System.IO.Packaging.PackagePart) when multiple
// threads call LoadComponent concurrently, corrupting its internal stream-tracking list
// (ArgumentOutOfRangeException deep inside CleanUpRequestedStreamsList). This is a known class of
// WPF/xunit flakiness, not a product bug - serializing the whole assembly's tests avoids it.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

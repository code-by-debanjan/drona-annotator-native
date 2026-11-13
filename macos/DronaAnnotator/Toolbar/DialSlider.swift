import SwiftUI

struct DialSlider: View {
    let label: String
    @Binding var value: Double
    let range: ClosedRange<Double>
    let suffix: String
    var vertical = false

    var body: some View {
        Group {
            if vertical {
                VStack(spacing: 4) {
                    Text(label).lineLimit(1).minimumScaleFactor(0.7)
                    slider.frame(width: 120).rotationEffect(.degrees(-90)).frame(width: 32, height: 120)
                    readout
                }
                .frame(width: 62)
            } else {
                HStack(spacing: 8) {
                    Text(label).frame(width: 65, alignment: .leading)
                    slider.frame(width: 160)
                    readout.frame(width: 48, alignment: .trailing)
                }
            }
        }
        .font(.system(size: 12))
    }

    private var slider: some View {
        Slider(value: $value, in: range, step: 1).accessibilityLabel(label)
    }

    private var readout: some View {
        Text("\(Int(value.rounded()))\(suffix)").font(.system(.body, design: .monospaced))
    }
}

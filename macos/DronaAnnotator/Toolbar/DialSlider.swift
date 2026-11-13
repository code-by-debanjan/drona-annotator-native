import SwiftUI

struct DialSlider: View {
    let label: String
    @Binding var value: Double
    let range: ClosedRange<Double>
    let suffix: String

    var body: some View {
        HStack(spacing: 8) {
            Text(label).frame(width: 65, alignment: .leading)
            Slider(value: $value, in: range, step: 1)
                .frame(width: 160)
                .accessibilityLabel(label)
            Text("\(Int(value.rounded()))\(suffix)")
                .font(.system(.body, design: .monospaced))
                .frame(width: 48, alignment: .trailing)
        }
        .font(.system(size: 12))
    }
}

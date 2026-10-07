# Parity

Lists every behavior in Spec section 3 with its status in each app and any intentional difference (Spec 4.3). Updated at the end of every scenario once the behavior is implemented by whichever app is active.

| Rule / behavior                                                                      | Windows                      | macOS   | Difference                                                                    |
| ------------------------------------------------------------------------------------ | ---------------------------- | ------- | ----------------------------------------------------------------------------- |
| C-TOOL-1 Arrow geometry                                                              | Done                         | Pending | none intended                                                                 |
| C-TOOL-2 Rectangle/ellipse normalization                                             | Done                         | Pending | none intended                                                                 |
| C-TOOL-3 Pen smoothing                                                               | Done                         | Pending | none intended                                                                 |
| C-TOOL-4 Style range clamping                                                        | Done                         | Pending | none intended                                                                 |
| C-TOOL-5 Style fixed at shape creation                                               | Done                         | Pending | none intended                                                                 |
| C-SET-3 8 fixed swatches                                                             | Done                         | Pending | none intended                                                                 |
| C-KEY-2 Default shortcut bindings per OS                                             | Done (Windows defaults only) | Pending | Windows and macOS defaults differ by design (Ctrl vs Cmd); see Spec 3.6 table |
| C-HIST-1 Undo removes the most recent mark on any display                            | Done                         | Pending | none intended                                                                 |
| C-HIST-2 A new mark clears Redo                                                      | Done                         | Pending | none intended                                                                 |
| C-HIST-3 Clear all is one undo step                                                  | Done                         | Pending | none intended                                                                 |
| C-HIST-4 Depth cap of 200 commands                                                   | Done                         | Pending | none intended                                                                 |
| C-HIST-5 Marks of an unplugged display return when it reconnects                     | Done                         | Pending | none intended                                                                 |
| C-DISP-2 Hot-plug debounced 300 ms (debounce only; overlay add/remove is Scenario 8) | Done                         | Pending | none intended                                                                 |
| C-DISP-4 Display ids are stable; names fall back to "Display N"                      | Done                         | Pending | none intended                                                                 |
| C-DISP-1 One overlay per display covers the whole monitor                           | Done                         | Pending | none intended                                                                 |
| C-DISP-5 Layer order: overlays, toolbar, dialogs                                     | Done (overlay ordering only; no toolbar/dialog windows exist yet) | Pending | none intended |


# Design guide

Haulday is used all day by people who are on the phone at the same time. So the screen has one job: give the answer before they finish the question.

## The idea: road signs

A driver reads a sign in a second, at 100 km/h. A dispatcher needs the same. That is where the shapes, the letters and the colours come from:

- A trip is a **sign with an arrow**. It starts on the pickup day and points to the delivery.
- The letters are made from **Overpass**, a font based on the lettering on road signs.
- There are few colours, and each has one meaning.

## Colours

| Colour | Means |
|---|---|
| Orange `#F47A20` | On the road now. Never a button, never decoration |
| Blue `#00558C` | You can click this, or you are here |
| Light blue `#C3DBE9` | Planned |
| Grey `#E3E8EB` | Done |
| Stripes | In repair, cannot be used |
| Red `#A3261B` | A problem you can fix |

Orange is loud, so it is kept for the thing that matters most. A test counts the orange signs and compares them with the trips on the road (`Orange_is_only_used_for_trips_on_the_road`).

**Colour never works alone.** Repair has a pattern, a status has a word, and today has its own column. About one man in twelve does not see colours the way you do.

## Rules for every page

1. **The answer is the headline.** The board says "3 on the road, 2 vehicles free, 1 in repair". Income says the amount. Not "Dashboard".
2. **One strong button.** Everything else on the page is quieter.
3. **The form stays beside the list.** Nobody loses their place, and no window covers another.
4. **Ask in the order people think.** Days first, then only the vehicles that are free.
5. **Say what to do.** "HD-201 already has a job on those days", not "Error 2627".
6. **Ask before deleting**, in the same place, not in a pop-up.
7. **Photos only where they help.** A photo of the truck is faster than a plate number. Each vehicle has its own, shown whole.
8. **Hide what a role cannot use.** A button that always answers "no" is noise. The real lock is in the database code.

## Words

Plain words, the ones used at the desk: "on the road", not "in transit". A button says what it does: **Save transport**, not **Submit**. After saving, the message uses the same word: "The transport was saved".

## Measured, not guessed

These are tests, so a later change cannot break them without anyone seeing it:

| What | Where |
|---|---|
| Text has enough contrast on its background | `Text_is_readable_on_its_background` |
| No text is cut and nothing is covered, also in the smallest window | `Page_shows_everything_whole` |
| Every input has an edge you can see | `Every_input_has_an_edge_that_can_be_seen` |
| Everything has a name for screen readers | `Everything_that_can_be_used_has_a_name_for_screen_readers` |

One of them earned its place at once. The password box drew its edge in a colour of its own, so light that the box could hardly be seen. It looked fine in the design file. The test looks at a photo of the real screen, and found it.

## Where to change things

All colours, letters and buttons are in `Haulday/Ui/Theme.xaml`, all inputs in `Haulday/Ui/Forms.xaml`. A colour written anywhere else is a mistake. The logo files are in `docs/brand`.

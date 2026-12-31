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

Orange is loud, so it is kept for the thing that matters most. A test checks that only a trip that is on the road today is marked for it (`Sign_says_if_the_trip_is_on_the_road_today`). That the mark is drawn in orange is checked by eye.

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

One thing can be worked out from the colours alone, so it is a test: text has enough contrast on its background (`Colours_have_enough_contrast_to_read`).

The rest needs eyes. Look at these after every change to a window:

- No text is cut and nothing is covered, also in the smallest window
- Every input has an edge you can see
- The Tab key reaches everything, and a screen reader has a name for it

Look at the running app, not at the design file. The password box once drew its edge in a colour of its own, so light that the box could hardly be seen. In the design file it looked fine.

## Where to change things

All colours, letters and buttons are in `Haulday/Ui/Theme.xaml`, all inputs in `Haulday/Ui/Forms.xaml`. A colour written anywhere else is a mistake. The logo files are in `docs/brand`.

# Report manual checks

Open `report.html` in a browser and use CSV files from one benchmark run.

1. Load `repetitions.csv`. Confirm the operation and client filters become active and the latency, throughput, and reliability sections show data.
2. Load `latency-samples.csv`. Confirm the distribution and per-transport histograms appear.
3. Change the operation and client filters. Confirm both the repetition charts and latency charts update.
4. Load an empty CSV, a text file renamed to `.csv`, and a CSV missing required columns. Confirm a readable error appears below the related file picker and the page remains usable.
5. Load a CSV with a quoted field containing a comma, escaped quotes, and a line break. Confirm it loads without a parsing error.
6. Load the sample CSV before the repetition CSV. Confirm the page explains that filters are needed, then draws the distribution once the repetition file is loaded.
7. Check keyboard navigation, the skip link, focus indicators, and the reliability table at a narrow viewport.
8. Compare each chart with its data table. The distribution table should include P50, P90, P95, and P99; the histogram table should list each bin and count.
9. Edit a copy of either CSV to include invalid numeric text, a negative latency, or a non-boolean `Succeeded` value. Confirm the related file picker shows a row-specific error.

const fileInput = document.getElementById('file');
const samplesInput = document.getElementById('samplesFile');
const operationSelect = document.getElementById('operation');
const clientsSelect = document.getElementById('clients');
const summary = document.getElementById('summary');

const mechanisms = ['NamedPipes', 'gRPC', 'WebSockets'];
const colors = ['#3478c8', '#6a9c74', '#df8c37'];
const svgNamespace = 'http://www.w3.org/2000/svg';

let rows = [];
let samples = [];

function parseCsv(text) {
  const records = [];
  let record = [];
  let value = '';
  let quoted = false;

  for (let index = 0; index < text.length; index += 1) {
    const character = text[index];

    if (quoted) {
      if (character === '"' && text[index + 1] === '"') {
        value += '"';
        index += 1;
      } else if (character === '"') {
        quoted = false;
      } else {
        value += character;
      }
      continue;
    }

    if (character === '"' && value === '') {
      quoted = true;
    } else if (character === ',') {
      record.push(value);
      value = '';
    } else if (character === '\n' || character === '\r') {
      if (character === '\r' && text[index + 1] === '\n') index += 1;
      record.push(value);
      if (record.some(field => field !== '')) records.push(record);
      record = [];
      value = '';
    } else {
      value += character;
    }
  }

  if (quoted) throw new Error('The file has an unclosed quoted field.');
  record.push(value);
  if (record.some(field => field !== '')) records.push(record);
  if (records.length < 2) throw new Error('The CSV has a header but no data rows.');

  const headers = records[0].map((header, index) =>
    index === 0 ? header.replace(/^\uFEFF/, '').trim() : header.trim()
  );
  if (headers.some(header => !header)) throw new Error('The CSV contains an empty column name.');
  if (new Set(headers).size !== headers.length) throw new Error('The CSV contains duplicate column names.');

  return records.slice(1).map((fields, rowIndex) => {
    if (fields.length !== headers.length) {
      throw new Error(`Row ${rowIndex + 2} has ${fields.length} columns; expected ${headers.length}.`);
    }
    return Object.fromEntries(headers.map((header, index) => [header, fields[index].trim()]));
  });
}

function requireColumns(data, columns, fileName) {
  const missing = columns.filter(column => !(column in data[0]));
  if (missing.length) {
    throw new Error(`${fileName} is missing required columns: ${missing.join(', ')}.`);
  }
}

function validateValues(data, fileName, numericColumns, booleanColumns = []) {
  data.forEach((row, index) => {
    const rowNumber = index + 2;
    numericColumns.forEach(column => {
      const value = Number(row[column]);
      if (row[column] === '' || !Number.isFinite(value)) {
        throw new Error(`${fileName}, row ${rowNumber}: ${column} must be a valid number.`);
      }
      if (value < 0) {
        throw new Error(`${fileName}, row ${rowNumber}: ${column} cannot be negative.`);
      }
    });
    booleanColumns.forEach(column => {
      if (!['true', 'false'].includes(row[column].toLowerCase())) {
        throw new Error(`${fileName}, row ${rowNumber}: ${column} must be true or false.`);
      }
    });
    ['Operation', 'ConcurrentClients', 'Mechanism'].forEach(column => {
      if (!row[column]) throw new Error(`${fileName}, row ${rowNumber}: ${column} cannot be empty.`);
    });
  });
}

function setMessage(element, message, isError = false) {
  element.textContent = message;
  element.classList.toggle('error', isError);
}

function populate(select, values) {
  select.replaceChildren(...values.map(value => {
    const option = document.createElement('option');
    option.value = value;
    option.textContent = value;
    return option;
  }));
  select.disabled = values.length === 0;
}

function makeSvg(viewBox, label) {
  const svg = document.createElementNS(svgNamespace, 'svg');
  svg.setAttribute('viewBox', viewBox);
  svg.setAttribute('role', 'img');
  svg.setAttribute('aria-label', label);
  return svg;
}

function makeSvgElement(svg, name, attributes = {}) {
  const element = document.createElementNS(svgNamespace, name);
  Object.entries(attributes).forEach(([key, value]) => element.setAttribute(key, value));
  svg.append(element);
  return element;
}

function showEmpty(target, message) {
  target.replaceChildren();
  target.className = 'empty';
  target.textContent = message;
}

function renderDataTable(target, captionText, columns, data) {
  target.replaceChildren();
  if (!data.length) return;

  const wrapper = document.createElement('div');
  wrapper.className = 'table-scroll chart-data';
  const table = document.createElement('table');
  const caption = document.createElement('caption');
  caption.textContent = captionText;
  const head = document.createElement('thead');
  const headerRow = document.createElement('tr');
  columns.forEach(column => {
    const header = document.createElement('th');
    header.scope = 'col';
    header.textContent = column.label;
    headerRow.append(header);
  });
  head.append(headerRow);
  const body = document.createElement('tbody');
  data.forEach(row => {
    const tableRow = document.createElement('tr');
    columns.forEach((column, index) => {
      const cell = document.createElement(index === 0 ? 'th' : 'td');
      if (index === 0) cell.scope = 'row';
      cell.textContent = column.format ? column.format(row) : row[column.key];
      tableRow.append(cell);
    });
    body.append(tableRow);
  });
  table.append(caption, head, body);
  wrapper.append(table);
  target.append(wrapper);
}

function svgBars(target, values, fields, formatter, label) {
  if (!values.length) {
    showEmpty(target, 'No rows match these selections.');
    return;
  }

  target.replaceChildren();
  target.className = '';
  const width = 480;
  const height = 235;
  const left = 58;
  const right = 12;
  const top = 18;
  const base = 185;
  const plotWidth = width - left - right;
  const max = Math.max(1, ...values.flatMap(row => fields.map(field => Number(row[field.key]) || 0))) * 1.12;
  const svg = makeSvg(`0 0 ${width} ${height}`, label);
  makeSvgElement(svg, 'line', { x1: left, x2: width - right, y1: base, y2: base, class: 'axis' });

  const groupWidth = plotWidth / values.length;
  const barWidth = Math.min(48, groupWidth / (fields.length + 1));
  values.forEach((row, rowIndex) => {
    fields.forEach((field, fieldIndex) => {
      const value = Number(row[field.key]) || 0;
      const barHeight = (base - top) * value / max;
      const x = left + rowIndex * groupWidth + groupWidth / 2
        + (fieldIndex - (fields.length - 1) / 2) * (barWidth + 4) - barWidth / 2;
      makeSvgElement(svg, 'rect', {
        x,
        y: base - barHeight,
        width: barWidth,
        height: barHeight,
        class: `bar ${field.class || ''}`
      });
      const valueLabel = makeSvgElement(svg, 'text', {
        x: x + barWidth / 2,
        y: Math.max(12, base - barHeight - 4),
        'text-anchor': 'middle',
        class: 'bar-label'
      });
      valueLabel.textContent = formatter(value);
    });

    const transportLabel = makeSvgElement(svg, 'text', {
      x: left + rowIndex * groupWidth + groupWidth / 2,
      y: base + 20,
      'text-anchor': 'middle',
      class: 'bar-label'
    });
    transportLabel.textContent = row.Mechanism;
  });

  const legend = document.createElement('p');
  legend.className = 'muted';
  legend.textContent = fields.map(field => field.label).join(' | ');
  target.append(svg, legend);
}

function successfulSamples() {
  if (!operationSelect.value || !clientsSelect.value) return [];
  return samples.filter(row => row.Operation === operationSelect.value
    && row.ConcurrentClients === clientsSelect.value
    && row.Succeeded.toLowerCase() === 'true');
}

function drawDistribution(selected) {
  const target = document.getElementById('distribution');
  const dataTarget = document.getElementById('distributionData');
  if (!samples.length) {
    dataTarget.replaceChildren();
    showEmpty(target, 'Choose latency-samples.csv to view the distribution.');
    return;
  }
  if (!selected.length) {
    dataTarget.replaceChildren();
    showEmpty(target, operationSelect.value
      ? 'No successful latency samples match these selections.'
      : 'Load repetitions.csv and choose an operation and client count to filter samples.');
    return;
  }

  const series = mechanisms.map((name, index) => ({
    name,
    index,
    values: selected.filter(row => row.Mechanism === name)
      .map(row => Number(row.LatencyMs)).filter(value => value > 0).sort((a, b) => a - b)
  })).filter(item => item.values.length);
  if (!series.length) {
    dataTarget.replaceChildren();
    showEmpty(target, 'No positive latency values were found for the selected transports.');
    return;
  }

  target.replaceChildren();
  target.className = '';
  const width = 760;
  const height = 330;
  const left = 64;
  const right = 18;
  const top = 18;
  const bottom = 52;
  const plotWidth = width - left - right;
  const plotHeight = height - top - bottom;
  const allValues = series.flatMap(item => item.values);
  renderDataTable(dataTarget, 'Latency percentiles by transport', [
    { key: 'name', label: 'Transport' },
    { key: 'count', label: 'Successful requests' },
    ...[50, 90, 95, 99].map(percentile => ({
      key: `p${percentile}`,
      label: `P${percentile} (ms)`,
      format: item => item.values[Math.ceil(item.values.length * percentile / 100) - 1].toFixed(3)
    }))
  ], series.map(item => ({
    ...item,
    count: item.values.length,
    p50: item.values[Math.ceil(item.values.length * 0.5) - 1],
    p90: item.values[Math.ceil(item.values.length * 0.9) - 1],
    p95: item.values[Math.ceil(item.values.length * 0.95) - 1],
    p99: item.values[Math.ceil(item.values.length * 0.99) - 1]
  })));
  const min = Math.min(...allValues);
  const max = Math.max(...allValues);
  const lowLog = Math.log10(min);
  const highLog = Math.log10(max > min ? max : min * 1.01);
  const x = value => left + (Math.log10(value) - lowLog) / (highLog - lowLog || 1) * plotWidth;
  const y = percent => top + plotHeight - percent / 100 * plotHeight;
  const svg = makeSvg(`0 0 ${width} ${height}`, 'Cumulative request latency distribution by transport');

  [0, 25, 50, 75, 100].forEach(percent => {
    const lineY = y(percent);
    makeSvgElement(svg, 'line', { x1: left, x2: width - right, y1: lineY, y2: lineY, class: 'cdf-grid' });
    const label = makeSvgElement(svg, 'text', { x: left - 8, y: lineY + 4, 'text-anchor': 'end', class: 'cdf-label' });
    label.textContent = `${percent}%`;
  });
  makeSvgElement(svg, 'path', { d: `M${left},${top}V${top + plotHeight}H${width - right}`, class: 'cdf-axis' });

  const ticks = [min, 0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 20, 50, 100, 200, 500, max]
    .filter((value, index, list) => value >= min && value <= max && list.indexOf(value) === index)
    .sort((a, b) => a - b);
  ticks.forEach(value => {
    const label = makeSvgElement(svg, 'text', { x: x(value), y: top + plotHeight + 20, 'text-anchor': 'middle', class: 'cdf-label' });
    label.textContent = Number(value.toPrecision(2)).toString();
  });
  const xLabel = makeSvgElement(svg, 'text', { x: left + plotWidth / 2, y: height - 7, 'text-anchor': 'middle', class: 'cdf-label' });
  xLabel.textContent = 'Latency (ms, log scale)';

  series.forEach(item => {
    const step = Math.max(1, Math.floor(item.values.length / 700));
    const points = [];
    for (let index = 0; index < item.values.length; index += step) {
      points.push(`${x(item.values[index]).toFixed(1)},${y(index / (item.values.length - 1 || 1) * 100).toFixed(1)}`);
    }
    const last = item.values.at(-1);
    const endPoint = `${x(last).toFixed(1)},${y(100).toFixed(1)}`;
    if (points.at(-1) !== endPoint) points.push(endPoint);
    makeSvgElement(svg, 'polyline', { points: points.join(' '), class: 'cdf-line', stroke: colors[item.index] });
  });

  const legend = document.createElement('p');
  legend.className = 'muted';
  legend.textContent = series.map(item => `${item.name}: ${item.values.length.toLocaleString()} successful requests`).join(' | ');
  target.append(svg, legend);
}

function drawHistogram(selected) {
  const target = document.getElementById('histogram');
  if (!samples.length) {
    showEmpty(target, 'Choose latency-samples.csv to view the histogram.');
    return;
  }
  if (!selected.length) {
    showEmpty(target, operationSelect.value
      ? 'No successful latency samples match these selections.'
      : 'Load repetitions.csv and choose an operation and client count to filter samples.');
    return;
  }

  const width = 760;
  const height = 310;
  const left = 66;
  const right = 18;
  const top = 18;
  const bottom = 54;
  const plotWidth = width - left - right;
  const plotHeight = height - top - bottom;
  const binCount = 30;
  const series = mechanisms.map((name, index) => ({
    name,
    index,
    values: selected.filter(row => row.Mechanism === name)
      .map(row => Number(row.LatencyMs)).filter(Number.isFinite).filter(value => value >= 0).sort((a, b) => a - b)
  })).filter(item => item.values.length);
  const counts = series.map(item => {
    const cap = item.values[Math.ceil(item.values.length * 0.99) - 1] || item.values.at(-1) || 1;
    const bins = Array(binCount).fill(0);
    let tail = 0;
    item.values.forEach(value => {
      if (value > cap) {
        tail += 1;
        return;
      }
      const bin = Math.min(binCount - 1, Math.floor(value / cap * binCount));
      bins[bin] += 1;
    });
    return { ...item, cap, bins, tail };
  });

  target.replaceChildren();
  target.className = '';
  const peak = Math.max(1, ...counts.flatMap(item => item.bins));
  const y = value => top + plotHeight - value / peak * plotHeight;
  const groupWidth = plotWidth / binCount;
  const barWidth = groupWidth * 0.82;
  const tickStep = Math.max(1, Math.ceil(peak / 4));

  counts.forEach(item => {
    const graph = document.createElement('section');
    graph.className = 'histogram-graph';
    const title = document.createElement('h3');
    title.textContent = item.name;
    graph.append(title);
    const svg = makeSvg(`0 0 ${width} ${height}`, `${item.name} request latency histogram`);

    for (let value = 0; value <= peak; value += tickStep) {
      const lineY = y(value);
      makeSvgElement(svg, 'line', { x1: left, x2: width - right, y1: lineY, y2: lineY, class: 'cdf-grid' });
      const label = makeSvgElement(svg, 'text', { x: left - 8, y: lineY + 4, 'text-anchor': 'end', class: 'cdf-label' });
      label.textContent = value.toLocaleString();
    }
    item.bins.forEach((value, index) => {
      const barHeight = value / peak * plotHeight;
      makeSvgElement(svg, 'rect', {
        x: left + index * groupWidth + (groupWidth - barWidth) / 2,
        y: top + plotHeight - barHeight,
        width: barWidth,
        height: barHeight,
        fill: colors[item.index]
      });
    });
    for (let tick = 0; tick <= 10; tick += 1) {
      const value = item.cap * tick / 10;
      const tickX = left + value / item.cap * plotWidth;
      makeSvgElement(svg, 'line', { x1: tickX, x2: tickX, y1: top, y2: top + plotHeight, class: 'cdf-grid' });
      const label = makeSvgElement(svg, 'text', { x: tickX, y: top + plotHeight + 20, 'text-anchor': 'middle', class: 'cdf-label' });
      label.textContent = value.toFixed(item.cap < 1 ? 3 : item.cap < 10 ? 2 : 1);
    }
    makeSvgElement(svg, 'path', { d: `M${left},${top}V${top + plotHeight}H${width - right}`, class: 'cdf-axis' });
    const xLabel = makeSvgElement(svg, 'text', { x: left + plotWidth / 2, y: height - 7, 'text-anchor': 'middle', class: 'cdf-label' });
    xLabel.textContent = 'Latency (ms)';

    const note = document.createElement('p');
    note.className = 'muted';
    note.textContent = `P99: ${item.cap.toFixed(item.cap < 1 ? 3 : item.cap < 10 ? 2 : 1)} ms | ${item.tail.toLocaleString()} requests above P99 (${item.values.length.toLocaleString()} successful requests total)`;
    graph.append(svg, note);
    target.append(graph);
  });
}

function update() {
  if (!rows.length) {
    showEmpty(document.getElementById('latency'), 'Choose repetitions.csv to view the chart.');
    showEmpty(document.getElementById('throughput'), 'Choose repetitions.csv to view the chart.');
    showEmpty(document.getElementById('details'), 'No data loaded.');
    drawDistribution(successfulSamples());
    drawHistogram(successfulSamples());
    return;
  }
  const operation = operationSelect.value;
  const clientCount = clientsSelect.value;
  const chosen = rows.filter(row => row.Operation === operation && row.ConcurrentClients === clientCount);
  const reliabilityRows = rows.filter(row => row.ConcurrentClients === clientCount);
  const byMechanism = mechanisms.map(name => {
    const group = chosen.filter(row => row.Mechanism === name);
    if (!group.length) return null;
    const average = key => group.reduce((total, row) => total + Number(row[key] || 0), 0) / group.length;
    const sum = key => group.reduce((total, row) => total + Number(row[key] || 0), 0);
    return {
      Mechanism: name,
      MedianLatencyMs: average('MedianLatencyMs'),
      P95LatencyMs: average('P95LatencyMs'),
      ThroughputRequestsPerSecond: average('ThroughputRequestsPerSecond'),
      SuccessfulRequests: sum('SuccessfulRequests'),
      TotalRequests: sum('TotalRequests'),
      FailedRequests: sum('FailedRequests'),
      Timeouts: sum('Timeouts'),
      WorkerAverageCpuPercent: average('WorkerAverageCpuPercent'),
      WorkerPeakWorkingSetMb: Math.max(...group.map(row => Number(row.WorkerPeakWorkingSetMb) || 0))
    };
  }).filter(Boolean);
  const reliabilityByMechanism = mechanisms.map(name => {
    const group = reliabilityRows.filter(row => row.Mechanism === name);
    if (!group.length) return null;
    const sum = key => group.reduce((total, row) => total + Number(row[key] || 0), 0);
    const average = key => sum(key) / group.length;
    return {
      Mechanism: name,
      SuccessfulRequests: sum('SuccessfulRequests'),
      TotalRequests: sum('TotalRequests'),
      FailedRequests: sum('FailedRequests'),
      Timeouts: sum('Timeouts'),
      WorkerAverageCpuPercent: average('WorkerAverageCpuPercent'),
      WorkerPeakWorkingSetMb: Math.max(...group.map(row => Number(row.WorkerPeakWorkingSetMb) || 0))
    };
  }).filter(Boolean);

  svgBars(document.getElementById('latency'), byMechanism,
    [{ key: 'MedianLatencyMs', label: 'Median' }, { key: 'P95LatencyMs', label: 'P95', class: 'p95' }],
    value => value.toFixed(2), 'Median and P95 latency by transport');
  svgBars(document.getElementById('throughput'), byMechanism,
    [{ key: 'ThroughputRequestsPerSecond', label: 'Throughput' }],
    value => Math.round(value).toLocaleString(), 'Throughput by transport');

  const failures = byMechanism.reduce((total, row) => total + Number(row.FailedRequests), 0);
  const requests = byMechanism.reduce((total, row) => total + Number(row.TotalRequests), 0);
  setMessage(summary, `${operation} | ${clientCount} client(s) | ${requests.toLocaleString()} requests | ${failures} failures`);

  const detail = document.getElementById('details');
  detail.replaceChildren();
  detail.className = '';
  const wrapper = document.createElement('div');
  wrapper.className = 'table-scroll';
  const table = document.createElement('table');
  const head = document.createElement('thead');
  const headerRow = document.createElement('tr');
  ['Transport', 'Success / total (all operations)', 'Failures', 'Timeouts', 'Worker avg CPU', 'Worker peak memory'].forEach(label => {
    const header = document.createElement('th');
    header.scope = 'col';
    header.textContent = label;
    headerRow.append(header);
  });
  head.append(headerRow);
  const body = document.createElement('tbody');
  reliabilityByMechanism.forEach(row => {
    const tableRow = document.createElement('tr');
    const values = [row.Mechanism, `${row.SuccessfulRequests.toLocaleString()} / ${row.TotalRequests.toLocaleString()}`, row.FailedRequests.toLocaleString(),
      row.Timeouts.toLocaleString(),
      `${Number(row.WorkerAverageCpuPercent).toFixed(1)}%`,
      `${Number(row.WorkerPeakWorkingSetMb).toFixed(1)} MB`];
    values.forEach((value, index) => {
      const cell = document.createElement(index === 0 ? 'th' : 'td');
      if (index === 0) cell.scope = 'row';
      cell.textContent = value;
      tableRow.append(cell);
    });
    body.append(tableRow);
  });
  table.append(head, body);
  wrapper.append(table);
  detail.append(wrapper);

  const selectedSamples = successfulSamples();
  drawDistribution(selectedSamples);
  drawHistogram(selectedSamples);
}

async function loadCsv(input, requiredColumns, fileName, onSuccess, statusElement, numericColumns, booleanColumns = []) {
  const file = input.files[0];
  if (!file) return;

  try {
    const data = parseCsv(await file.text());
    requireColumns(data, requiredColumns, fileName);
    validateValues(data, fileName, numericColumns, booleanColumns);
    onSuccess(data);
    setMessage(statusElement, `Loaded ${file.name} (${data.length.toLocaleString()} rows).`);
  } catch (error) {
    onSuccess([]);
    setMessage(statusElement, error.message || 'Could not read this CSV file.', true);
  }
}

fileInput.addEventListener('change', () => loadCsv(
  fileInput,
  ['Operation', 'ConcurrentClients', 'Mechanism', 'MedianLatencyMs', 'P95LatencyMs',
    'ThroughputRequestsPerSecond', 'SuccessfulRequests', 'TotalRequests', 'FailedRequests',
    'Timeouts', 'WorkerAverageCpuPercent', 'WorkerPeakWorkingSetMb'],
  'repetitions.csv',
  data => {
    rows = data;
    if (!rows.length) {
      populate(operationSelect, []);
      populate(clientsSelect, []);
      setMessage(summary, 'No repetition data is loaded.');
      update();
      return;
    }
    populate(operationSelect, [...new Set(rows.map(row => row.Operation))].filter(Boolean));
    populate(clientsSelect, [...new Set(rows.map(row => row.ConcurrentClients))].filter(Boolean));
    update();
  },
  document.getElementById('repetitionsStatus'),
  ['MedianLatencyMs', 'P95LatencyMs', 'ThroughputRequestsPerSecond', 'SuccessfulRequests', 'TotalRequests',
    'FailedRequests', 'Timeouts', 'WorkerAverageCpuPercent', 'WorkerPeakWorkingSetMb']
));

samplesInput.addEventListener('change', () => loadCsv(
  samplesInput,
  ['Operation', 'ConcurrentClients', 'Mechanism', 'LatencyMs', 'Succeeded'],
  'latency-samples.csv',
  data => {
    samples = data;
    if (rows.length) update();
    else {
      drawDistribution([]);
      drawHistogram([]);
    }
  },
  document.getElementById('samplesStatus'),
  ['LatencyMs'],
  ['Succeeded']
));

operationSelect.addEventListener('change', update);
clientsSelect.addEventListener('change', update);


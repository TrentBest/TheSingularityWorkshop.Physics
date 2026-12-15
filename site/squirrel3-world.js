import {
  createSquirrel3World,
  createSquirrel3InfluenceWorld,
  squirrel3Hash,
  squirrel3Keyed,
  squirrel3Unit,
  verifyKeyedOrderIndependence,
  evaluateSquirrel3,
  evaluateSquirrelNoise5
} from "./squirrel3-core.js";

const canvas = document.querySelector("#world");
const gl = canvas?.getContext("webgl", { antialias: true, alpha: false });
const $ = selector => document.querySelector(selector);
const entry = $("#entry");
const seedInput = $("#seed-input");
const feedback = $("#console-feedback");
const keysDown = new Set();
const camera = { x: 0, y: 4, z: 28, yaw: 0, pitch: -0.025 };
let seed = 12345;
let points = createSquirrel3World(seed);
let influenceMode = false;
let selectedIndex = 0;
let previousTime = 0;
let lastQuality = null;
let pointBuffer = null;
let lineBuffer = null;
let pointProgram = null;
let lineProgram = null;
let viewProjectionLocation = null;
let pointAttributes = null;
let lineAttributes = null;
let pointerCaptured = false;
let graphicsReady = false;
let sequenceTimer = null;

const beats = [
  ["01 / THE QUESTION", "What if a random number had an address?", "A seed. A position. A stable answer—available before, after, or between every other calculation."],
  ["02 / THE REVEAL", "Random access. No shared dice.", "Squirrel3 turns a position and seed into a deterministic 32-bit value. The answer does not wait for a global stream."],
  ["03 / THE COMPOSITION", "Two contracts. Different jobs.", "Sequential streams preserve call order. Keyed samples preserve entity, tick, and purpose identity when execution order changes."],
  ["04 / THE PROOF", "Reorder the work. Keep the world.", "The proving ground evaluates keyed samples in reverse order and compares each result with its original identity."],
  ["05 / THE HANDOFF", "Now walk the field.", "Explore the generated point field, select a specimen, change the seed, and inspect the exact key that created it."]
];

function compileShader(type, source) {
  const shader = gl.createShader(type);
  gl.shaderSource(shader, source);
  gl.compileShader(shader);
  if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
    const message = gl.getShaderInfoLog(shader);
    gl.deleteShader(shader);
    throw new Error(message || "WebGL shader compilation failed.");
  }
  return shader;
}

function createProgram(vertexSource, fragmentSource) {
  const program = gl.createProgram();
  gl.attachShader(program, compileShader(gl.VERTEX_SHADER, vertexSource));
  gl.attachShader(program, compileShader(gl.FRAGMENT_SHADER, fragmentSource));
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    const message = gl.getProgramInfoLog(program);
    gl.deleteProgram(program);
    throw new Error(message || "WebGL program linking failed.");
  }
  return program;
}

function initializeGraphics() {
  if (!gl) {
    $("#render-status").textContent = "WEBGL UNAVAILABLE · READOUT MODE";
    feedback.textContent = "This device does not expose WebGL. Numeric inspection and the deterministic test controls remain available.";
    return false;
  }
  const pointVertex = `
    attribute vec3 aPosition;
    attribute vec3 aColor;
    attribute float aSize;
    uniform mat4 uViewProjection;
    varying vec3 vColor;
    void main() {
      vec4 clip = uViewProjection * vec4(aPosition, 1.0);
      gl_Position = clip;
      gl_PointSize = clamp(aSize * (28.0 / max(1.0, clip.w)), 1.5, 7.5);
      vColor = aColor;
    }`;
  const pointFragment = `
    precision mediump float;
    varying vec3 vColor;
    void main() {
      vec2 p = gl_PointCoord - vec2(0.5);
      float radius = length(p);
      if (radius > 0.5) discard;
      float glow = 1.0 - smoothstep(0.18, 0.5, radius);
      gl_FragColor = vec4(vColor, 0.45 + glow * 0.55);
    }`;
  const lineVertex = `
    attribute vec3 aPosition;
    attribute vec3 aColor;
    uniform mat4 uViewProjection;
    varying vec3 vColor;
    void main() {
      gl_Position = uViewProjection * vec4(aPosition, 1.0);
      gl_PointSize = 1.0;
      vColor = aColor;
    }`;
  const lineFragment = `
    precision mediump float;
    varying vec3 vColor;
    void main() { gl_FragColor = vec4(vColor, 0.58); }`;
  pointProgram = createProgram(pointVertex, pointFragment);
  lineProgram = createProgram(lineVertex, lineFragment);
  pointAttributes = {
    position: gl.getAttribLocation(pointProgram, "aPosition"),
    color: gl.getAttribLocation(pointProgram, "aColor"),
    size: gl.getAttribLocation(pointProgram, "aSize")
  };
  lineAttributes = {
    position: gl.getAttribLocation(lineProgram, "aPosition"),
    color: gl.getAttribLocation(lineProgram, "aColor")
  };
  viewProjectionLocation = gl.getUniformLocation(pointProgram, "uViewProjection");
  lineBuffer = gl.createBuffer();
  pointBuffer = gl.createBuffer();
  gl.enable(gl.DEPTH_TEST);
  gl.enable(gl.BLEND);
  gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
  $("#render-status").textContent = "WEBGL FIELD ACTIVE";
  buildGrid();
  uploadPoints();
  return true;
}

function buildGrid() {
  if (!gl) return;
  const vertices = [];
  const addLine = (ax, ay, az, bx, by, bz, r, g, b) => {
    vertices.push(ax, ay, az, r, g, b, bx, by, bz, r, g, b);
  };
  for (let x = -100; x <= 100; x += 10) {
    const major = x % 50 === 0;
    addLine(x, 0, 40, x, 0, -260, major ? 0.20 : 0.10, major ? 0.62 : 0.34, major ? 0.68 : 0.44);
  }
  for (let z = 40; z >= -260; z -= 10) {
    const major = z % 50 === 0;
    addLine(-100, 0, z, 100, 0, z, major ? 0.20 : 0.10, major ? 0.62 : 0.34, major ? 0.68 : 0.44);
  }
  for (let y = 10; y <= 30; y += 10) {
    addLine(-100, y, -260, 100, y, -260, 0.10, 0.35, 0.43);
  }
  gl.bindBuffer(gl.ARRAY_BUFFER, lineBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(vertices), gl.STATIC_DRAW);
  window.gridVertexCount = vertices.length / 6;
}

function uploadPoints() {
  if (!gl) return;
  const vertices = [];
  for (const point of points) {
    vertices.push(point.x, point.y, point.z, ...point.color, point.size);
  }
  gl.bindBuffer(gl.ARRAY_BUFFER, pointBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(vertices), gl.STATIC_DRAW);
  $("#world-count").textContent = influenceMode ? `${points.length} INPUT / OUTPUT BIT PAIRS` : `${points.length} GENERATED ENTITIES`;
}

function perspective(fov, aspect, near, far) {
  const f = 1 / Math.tan(fov / 2);
  const nf = 1 / (near - far);
  return new Float32Array([
    f / aspect, 0, 0, 0,
    0, f, 0, 0,
    0, 0, (far + near) * nf, -1,
    0, 0, 2 * far * near * nf, 0
  ]);
}

function viewMatrix() {
  const cp = Math.cos(camera.pitch), sp = Math.sin(camera.pitch);
  const sy = Math.sin(camera.yaw), cy = Math.cos(camera.yaw);
  const forward = [sy * cp, sp, -cy * cp];
  const right = [cy, 0, sy];
  const up = [
    right[1] * forward[2] - right[2] * forward[1],
    right[2] * forward[0] - right[0] * forward[2],
    right[0] * forward[1] - right[1] * forward[0]
  ];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  return new Float32Array([
    right[0], up[0], -forward[0], 0,
    right[1], up[1], -forward[1], 0,
    right[2], up[2], -forward[2], 0,
    -dot(right, [camera.x, camera.y, camera.z]),
    -dot(up, [camera.x, camera.y, camera.z]),
    dot(forward, [camera.x, camera.y, camera.z]), 1
  ]);
}

function multiplyMatrices(a, b) {
  const out = new Float32Array(16);
  for (let column = 0; column < 4; column++) {
    for (let row = 0; row < 4; row++) {
      out[column * 4 + row] =
        a[row] * b[column * 4] +
        a[4 + row] * b[column * 4 + 1] +
        a[8 + row] * b[column * 4 + 2] +
        a[12 + row] * b[column * 4 + 3];
    }
  }
  return out;
}

function currentViewProjection() {
  const projection = perspective(Math.PI / 3.1, canvas.width / canvas.height, 0.1, 360);
  return multiplyMatrices(projection, viewMatrix());
}

function resize() {
  if (!gl) return;
  const ratio = Math.min(window.devicePixelRatio || 1, 2);
  const width = Math.max(1, Math.floor(canvas.clientWidth * ratio));
  const height = Math.max(1, Math.floor(canvas.clientHeight * ratio));
  if (canvas.width !== width || canvas.height !== height) {
    canvas.width = width;
    canvas.height = height;
    gl.viewport(0, 0, width, height);
  }
}

function bindPositionColor(program, attributes, buffer, stride, positionOffset, colorOffset) {
  gl.useProgram(program);
  gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
  gl.enableVertexAttribArray(attributes.position);
  gl.vertexAttribPointer(attributes.position, 3, gl.FLOAT, false, stride, positionOffset);
  gl.enableVertexAttribArray(attributes.color);
  gl.vertexAttribPointer(attributes.color, 3, gl.FLOAT, false, stride, colorOffset);
}

function render(timestamp) {
  const elapsed = previousTime === 0 ? 0 : Math.min(0.05, (timestamp - previousTime) / 1000);
  previousTime = timestamp;
  if (gl && graphicsReady) {
    resize();
    const matrix = currentViewProjection();
    gl.clearColor(0.018, 0.045, 0.075, 1);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.useProgram(lineProgram);
    gl.bindBuffer(gl.ARRAY_BUFFER, lineBuffer);
    gl.enableVertexAttribArray(lineAttributes.position);
    gl.vertexAttribPointer(lineAttributes.position, 3, gl.FLOAT, false, 24, 0);
    gl.enableVertexAttribArray(lineAttributes.color);
    gl.vertexAttribPointer(lineAttributes.color, 3, gl.FLOAT, false, 24, 12);
    gl.uniformMatrix4fv(gl.getUniformLocation(lineProgram, "uViewProjection"), false, matrix);
    gl.drawArrays(gl.LINES, 0, window.gridVertexCount || 0);

    gl.useProgram(pointProgram);
    gl.bindBuffer(gl.ARRAY_BUFFER, pointBuffer);
    gl.enableVertexAttribArray(pointAttributes.position);
    gl.vertexAttribPointer(pointAttributes.position, 3, gl.FLOAT, false, 28, 0);
    gl.enableVertexAttribArray(pointAttributes.color);
    gl.vertexAttribPointer(pointAttributes.color, 3, gl.FLOAT, false, 28, 12);
    gl.enableVertexAttribArray(pointAttributes.size);
    gl.vertexAttribPointer(pointAttributes.size, 1, gl.FLOAT, false, 28, 24);
    gl.uniformMatrix4fv(viewProjectionLocation, false, matrix);
    gl.drawArrays(gl.POINTS, 0, points.length);
  }

  if (elapsed > 0 && entry.hidden && !document.hidden) moveCamera(elapsed);
  requestAnimationFrame(render);
}

function moveCamera(delta) {
  const forward = Number(keysDown.has("KeyW") || keysDown.has("ArrowUp")) - Number(keysDown.has("KeyS") || keysDown.has("ArrowDown"));
  const lateral = Number(keysDown.has("KeyD") || keysDown.has("ArrowRight")) - Number(keysDown.has("KeyA") || keysDown.has("ArrowLeft"));
  const speed = keysDown.has("ShiftLeft") ? 34 : 18;
  camera.x += (Math.cos(camera.yaw) * lateral + Math.sin(camera.yaw) * forward) * speed * delta;
  camera.z += (Math.sin(camera.yaw) * lateral - Math.cos(camera.yaw) * forward) * speed * delta;
  camera.x = Math.max(-110, Math.min(110, camera.x));
  camera.z = Math.max(-12, Math.min(65, camera.z));
}

function projectPoint(point, matrix) {
  const x = point.x, y = point.y, z = point.z;
  const clipX = matrix[0] * x + matrix[4] * y + matrix[8] * z + matrix[12];
  const clipY = matrix[1] * x + matrix[5] * y + matrix[9] * z + matrix[13];
  const clipW = matrix[3] * x + matrix[7] * y + matrix[11] * z + matrix[15];
  if (clipW <= 0.1) return null;
  return {
    x: (clipX / clipW * 0.5 + 0.5) * canvas.clientWidth,
    y: (1 - (clipY / clipW * 0.5 + 0.5)) * canvas.clientHeight
  };
}

function selectNearest(screenX, screenY) {
  if (!gl) return;
  const matrix = currentViewProjection();
  let nearest = null;
  let nearestDistance = 34 * 34;
  for (let index = 0; index < points.length; index++) {
    const screen = projectPoint(points[index], matrix);
    if (!screen) continue;
    const distance = (screen.x - screenX) ** 2 + (screen.y - screenY) ** 2;
    if (distance < nearestDistance) {
      nearestDistance = distance;
      nearest = index;
    }
  }
  if (nearest !== null) {
    selectedIndex = nearest;
    showSelected();
    feedback.textContent = `SPECIMEN ${String(points[nearest].entityId).padStart(4, "0")} resolved from the stable key. No stream position was consumed.`;
  }
}

function showSelected() {
  const point = points[selectedIndex];
  if (!point) return;
  const labels = document.querySelectorAll(".readout dt");
  $("#selected-seed").textContent = seed.toString(16).toUpperCase().padStart(8, "0");
  if (influenceMode) {
    $("#selected-id").textContent = "INPUT " + String(point.inputBit).padStart(2, "0") + " → OUTPUT " + String(point.outputBit).padStart(2, "0");
    $("#selected-title").textContent = "Input/output bit influence";
    labels[1].textContent = "INPUT BIT"; labels[2].textContent = "OUTPUT BIT"; labels[3].textContent = "FLIP COUNT";
    labels[4].textContent = "FLIPS / SAMPLE"; labels[5].textContent = "FLIP RATE";
    $("#selected-entity").textContent = String(point.inputBit);
    $("#selected-tick").textContent = String(point.outputBit);
    $("#selected-purpose").textContent = String(point.flipCount);
    $("#selected-value").textContent = point.flipCount + " / " + lastQuality.influenceSampleCount;
    $("#selected-unit").textContent = (point.flipRate * 100).toFixed(2) + "%";
    $(".inspector-foot").textContent = "RAW SQUIRREL3 HASH · INPUT BIT → OUTPUT BIT";
  } else {
    $("#selected-id").textContent = "ENTITY " + String(point.entityId).padStart(4, "0");
    $("#selected-title").textContent = "Keyed sample";
    labels[1].textContent = "ENTITY ID"; labels[2].textContent = "LOGICAL TICK"; labels[3].textContent = "PURPOSE ID";
    labels[4].textContent = "UINT32 OUTPUT"; labels[5].textContent = "UNIT SAMPLE";
    $("#selected-entity").textContent = String(point.entityId);
    $("#selected-tick").textContent = String(point.logicalTick);
    $("#selected-purpose").textContent = String(point.purposeId);
    $("#selected-value").textContent = point.hash.toString(10);
    $("#selected-unit").textContent = (point.hash / 4294967296).toFixed(9);
    $(".inspector-foot").textContent = "KEY = SEED · ENTITY · TICK · PURPOSE";
  }
  $("#selected-position").textContent = point.x.toFixed(2) + ", " + point.y.toFixed(2) + ", " + point.z.toFixed(2);
}

function showQuality(report) {
  $("#quality-result").textContent = `${report.sampleCount.toLocaleString()} SAMPLES · ${report.distinctCount.toLocaleString()} DISTINCT · ${(report.uniqueRatio * 100).toFixed(2)}% UNIQUE`;
  $("#quality-bins").textContent = report.bins.join(" / ");
  const meanDeviation = report.bitBalance.reduce((sum, ratio) => sum + Math.abs(ratio - 0.5), 0) / report.bitBalance.length;
  $("#quality-balance").textContent = `${(meanDeviation * 100).toFixed(3)}% FROM 50/50`;
  $("#quality-avalanche").textContent = `${report.averageAvalancheBits.toFixed(2)} / 32 OUTPUT BITS`;
  $("#quality-highbit").textContent = `${report.highInputLowOutputZeroPaths} / 64 PATHS · ${(report.highInputLowOutputMeanInfluence * 100).toFixed(2)}% MEAN FLIPS`;
  $("#quality-chi").textContent = report.chiSquared.toFixed(2);
}

function compareAlgorithms() {
  const sampleCount = 16384;
  const squirrel3 = evaluateSquirrel3(seed, sampleCount);
  const noise5 = evaluateSquirrelNoise5(seed, sampleCount);
  const balanceDeviation = report => report.bitBalance.reduce(
    (sum, ratio) => sum + Math.abs(ratio - 0.5), 0) / report.bitBalance.length;
  const lines = [
    `SQUIRREL3 · ${squirrel3.sampleCount.toLocaleString()} samples · ${(squirrel3.uniqueRatio * 100).toFixed(2)}% unique · ${squirrel3.averageAvalancheBits.toFixed(2)} / 32 mean avalanche · ${squirrel3.highInputLowOutputZeroPaths}/64 high→low paths at zero`,
    `SQUIRRELNOISE5 · ${noise5.sampleCount.toLocaleString()} samples · ${(noise5.uniqueRatio * 100).toFixed(2)}% unique · ${noise5.averageAvalancheBits.toFixed(2)} / 32 mean avalanche · ${noise5.highInputLowOutputZeroPaths}/64 high→low paths at zero`,
    `Mean per-bit balance deviation: Squirrel3 ${(balanceDeviation(squirrel3) * 100).toFixed(3)}% · SquirrelNoise5 ${(balanceDeviation(noise5) * 100).toFixed(3)}%`
  ];
  $("#comparison-result").textContent = lines[0] + " | " + lines[1];
  $("#comparison-balance").textContent = lines[2];
  feedback.textContent = `CONTROLLED COMPARISON · seed ${seed} · ${sampleCount.toLocaleString()} positions · identical diagnostics. These are finite-sample diagnostics, not a quality certification or performance benchmark.`;
}

function regenerate() {
  const parsed = Number(seedInput.value);
  if (!Number.isInteger(parsed) || parsed < 0 || parsed > 0xffffffff) {
    feedback.textContent = "INVALID SEED: enter an unsigned 32-bit integer from 0 through 4,294,967,295.";
    seedInput.setAttribute("aria-invalid", "true");
    return;
  }
  seedInput.removeAttribute("aria-invalid");
  seed = parsed >>> 0;
  lastQuality = evaluateSquirrel3(seed, 16384);
  points = influenceMode ? createSquirrel3InfluenceWorld(lastQuality) : createSquirrel3World(seed);
  selectedIndex = 0;
  uploadPoints();
  showSelected();
  showQuality(lastQuality);
  $("#schedule-result").textContent = "READY TO TEST";
  feedback.textContent = `FIELD REGENERATED FROM SEED ${seed}. Every entity is addressed by stable identity.`;
}

function testSchedule() {
  const result = verifyKeyedOrderIndependence(seed, 20000);
  $("#schedule-result").textContent = result.passed ? `PASS · ${result.matches.toLocaleString()} / ${result.count.toLocaleString()}` : "FAIL";
  feedback.textContent = result.passed
    ? "PASS: 20,000 keyed samples matched when evaluated in reverse order. The schedule changed; the identity-to-value mapping did not."
    : "FAIL: a keyed value changed under reordered evaluation.";
}

function traceStream() {
  const stream = Array.from({ length: 8 }, (_, position) => squirrel3Hash(position, seed));
  feedback.textContent = `SEQUENTIAL TRACE · seed ${seed} · positions 0–7: ${stream.join(" · ")}. Insert a call and later stream consumers shift; keyed identities do not.`;
}

function beginSequence() {
  if (sequenceTimer !== null) window.clearInterval(sequenceTimer);
  let beat = 0;
  const show = () => {
    const [label, title, caption] = beats[beat];
    $("#entry-beat").textContent = label;
    $("#entry-title").textContent = title;
    $("#entry-caption").textContent = caption;
    $("#entry-progress").style.width = `${((beat + 1) / beats.length) * 100}%`;
  };
  show();
  sequenceTimer = window.setInterval(() => {
    beat++;
    if (beat >= beats.length) {
      window.clearInterval(sequenceTimer);
      sequenceTimer = null;
      enterWorld(false);
      return;
    }
    show();
  }, 3000);
}

function enterWorld(captureMouse) {
  if (sequenceTimer !== null) window.clearInterval(sequenceTimer);
  sequenceTimer = null;
  entry.hidden = true;
  canvas.focus({ preventScroll: true });
  if (captureMouse && canvas.requestPointerLock) {
    try { canvas.requestPointerLock(); } catch { /* Keyboard and click inspection remain available. */ }
  }
}

$("#begin-sequence").addEventListener("click", beginSequence);
$("#skip-entry").addEventListener("click", () => enterWorld(true));
$("#regenerate").addEventListener("click", regenerate);
$("#schedule-test").addEventListener("click", testSchedule);
$("#stream-test").addEventListener("click", traceStream);
$("#compare-algorithms").addEventListener("click", compareAlgorithms);
$("#bitfield-view").addEventListener("click", () => {
  influenceMode = !influenceMode;
  lastQuality = evaluateSquirrel3(seed, 16384);
  points = influenceMode ? createSquirrel3InfluenceWorld(lastQuality) : createSquirrel3World(seed);
  selectedIndex = 0;
  camera.x = 0; camera.y = 4; camera.z = 28; camera.yaw = 0; camera.pitch = -0.025;
  $("#bitfield-view").textContent = influenceMode ? "RETURN TO KEYED WORLD" : "VIEW BIT-INFLUENCE FIELD 3D";
  $("#field-mode").textContent = influenceMode ? "BIT MATRIX · X INPUT · Z OUTPUT · Y FLIP RATE" : "KEYED ENTITY FIELD";
  feedback.textContent = influenceMode
    ? "3D BIT-INFLUENCE FIELD: each marker is one input-bit/output-bit pair. X = input position bit; Z = output bit; height = observed flip rate across the first 256 base positions. Red, flat markers expose zero-influence paths."
    : "KEYED ENTITY FIELD RESTORED: each point is generated from stable seed/entity/tick/purpose identity.";
  uploadPoints();
  showSelected();
});
$("#next-sample").addEventListener("click", () => {
  selectedIndex = (selectedIndex + 1) % points.length;
  showSelected();
});
$("#capture-mouse").addEventListener("click", () => {
  if (canvas.requestPointerLock) canvas.requestPointerLock();
  else feedback.textContent = "Pointer capture is unavailable; use keyboard movement and click the field to inspect.";
});

canvas?.addEventListener("click", event => {
  if (document.pointerLockElement === canvas) {
    selectNearest(canvas.clientWidth / 2, canvas.clientHeight / 2);
  } else {
    const rect = canvas.getBoundingClientRect();
    selectNearest(event.clientX - rect.left, event.clientY - rect.top);
  }
});

document.addEventListener("pointerlockchange", () => {
  pointerCaptured = document.pointerLockElement === canvas;
  $("#capture-mouse").textContent = pointerCaptured ? "LOOK CAPTURED · ESC TO RELEASE" : "CAPTURE LOOK ↗";
  $("#control-hint").textContent = pointerCaptured
    ? "WASD / ARROWS MOVE · MOUSE LOOK · LEFT CLICK INSPECT · ESC RELEASES LOOK"
    : "WASD / ARROWS MOVE · CLICK FIELD TO INSPECT · CAPTURE LOOK FOR MOUSE AIM";
});
document.addEventListener("mousemove", event => {
  if (!pointerCaptured || !entry.hidden) return;
  camera.yaw -= event.movementX * 0.0022;
  camera.pitch = Math.max(-1.15, Math.min(1.15, camera.pitch - event.movementY * 0.0018));
});
document.addEventListener("keydown", event => {
  if (["INPUT", "BUTTON", "A"].includes(document.activeElement?.tagName)) return;
  if (/^(KeyW|KeyA|KeyS|KeyD|ArrowUp|ArrowDown|ArrowLeft|ArrowRight|ShiftLeft)$/.test(event.code)) {
    keysDown.add(event.code);
    event.preventDefault();
  }
});
document.addEventListener("keyup", event => keysDown.delete(event.code));
window.addEventListener("blur", () => keysDown.clear());
document.addEventListener("visibilitychange", () => { if (document.hidden) keysDown.clear(); });

if (gl) {
  try {
    graphicsReady = initializeGraphics();
  } catch (error) {
    $("#render-status").textContent = "WEBGL INITIALIZATION FAILED";
    feedback.textContent = `Rendering unavailable: ${error.message}. Numeric Squirrel3 inspection remains available.`;
  }
} else {
  initializeGraphics();
}
showSelected();
lastQuality = evaluateSquirrel3(seed, 16384);
showQuality(lastQuality);
$("#schedule-result").textContent = "NOT YET TESTED";
requestAnimationFrame(render);

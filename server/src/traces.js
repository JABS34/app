import { SpanStatusCode, trace } from '@opentelemetry/api';
import { NodeTracerProvider } from '@opentelemetry/sdk-trace-node';

const SLOW = 1000, MINE = 'berneox';
const tracer = trace.getTracer(MINE);

/** Measures a step. It costs nearly nothing while nobody watches. */
export const timed = (name, work) => tracer.startActiveSpan(name, async span => {
  try {
    return await work();
  } catch (error) {
    // A refusal is an answer like any other. The message stays out: it could carry something of the player.
    if (!error.expected) span.setStatus({ code: SpanStatusCode.ERROR, message: String(error.code ?? error.name) });
    throw error;
  } finally {
    span.end();
  }
});

/**
 * Keeps the steps of each request with OpenTelemetry, those of Firestore included, and writes only the slow
 * ones and the ones that failed. Each is one line that Google Cloud Logging can count and search. Only names
 * and times are written, never what the player sent.
 */
export class SlowTraces {
  #open = new Map();
  constructor({ slow = SLOW, write = line => console.warn(line) } = {}) {
    this.slow = slow;
    this.write = write;
  }

  onStart(span) {
    if (!span.parentSpanContext) this.#open.set(span.spanContext().traceId, []);
  }

  onEnd(span) {
    const id = span.spanContext().traceId, steps = this.#open.get(id);
    // Something that ends after its request has nobody to be told to.
    if (!steps) return;
    steps.push(span);
    if (span.parentSpanContext) return;
    this.#open.delete(id);
    // Firestore also calls a failure what here is an answer, such as a payment sent twice, and it writes in it the
    // names of accounts and payments. Its steps only give their times.
    const failed = steps.find(step => step.instrumentationScope.name === MINE && step.status.code === SpanStatusCode.ERROR);
    if (millisecondsOf(span.duration) < this.slow && !failed) return;
    this.write(JSON.stringify({
      severity: failed ? 'ERROR' : 'WARNING', message: failed ? 'request failed' : 'slow request', name: span.name, ms: millisecondsOf(span.duration), error: failed?.status.message,
      steps: steps.slice(0, 40).map(step => ({ name: step.name, at: millisecondsOf(step.startTime) - millisecondsOf(span.startTime), ms: millisecondsOf(step.duration) }))
    }));
  }

  forceFlush() { return Promise.resolve(); }
  shutdown() { return Promise.resolve(); }
}

export const watch = options => new NodeTracerProvider({ spanProcessors: [new SlowTraces(options)] }).register();

const millisecondsOf = ([seconds, nanoseconds]) => Math.round(seconds * 1000 + nanoseconds / 1e6);

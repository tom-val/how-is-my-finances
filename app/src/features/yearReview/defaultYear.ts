/** The year worth looking back on: this one in December, otherwise the last finished one. */
export function defaultReviewYear(now = new Date()): number {
  return now.getMonth() === 11 ? now.getFullYear() : now.getFullYear() - 1;
}

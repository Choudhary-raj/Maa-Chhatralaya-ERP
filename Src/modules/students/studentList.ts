import type { StudentListItemDto } from '../../core/api';

export const PAGE_SIZE = 25;
export const SEARCH_DEBOUNCE_MS = 300;
/** The backend rejects longer searches with 400. */
export const MAX_SEARCH_LENGTH = 100;

export type StatusFilter = 'all' | 'active' | 'inactive';

export function statusToIsActive(status: StatusFilter): boolean | null {
  return status === 'all' ? null : status === 'active';
}

/** The text sent to the server: trimmed and capped; blank means no text filter. */
export function normalizeSearch(raw: string): string {
  return raw.trim().slice(0, MAX_SEARCH_LENGTH);
}

export function hasActiveFilters(search: string, branchId: number | null, status: StatusFilter): boolean {
  return normalizeSearch(search) !== '' || branchId !== null || status !== 'all';
}

/** "Showing 26–50 of 61". Based on what the server returned, never on a guess. */
export function rangeLabel(page: number, pageSize: number, shown: number, totalCount: number): string {
  if (totalCount === 0 || shown === 0) return totalCount === 0 ? 'No students' : `No students on page ${page}`;
  const first = (page - 1) * pageSize + 1;
  return `Showing ${first}–${first + shown - 1} of ${totalCount}`;
}

/** Name of a branch/room/bed, or a neutral dash when the server could not resolve it. */
export function placeName(name: string | null | undefined): string {
  return name && name.trim() !== '' ? name : '—';
}

export function branchLabel(row: Pick<StudentListItemDto, 'branchId' | 'branchName'>): string {
  return row.branchName && row.branchName.trim() !== '' ? row.branchName : `Branch #${row.branchId}`;
}

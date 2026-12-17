// Shared Dialog changes of T-06 (AI Lead, Q12): focus returns to the given `opener` even when the browser did not
// focus it on click (WebKit), and with no field the primary button has focus so Enter confirms (ui-spec §13).
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { initI18n } from '../../shared/lib/i18n';
import { Dialog } from '../../shared/ui/Dialog';

function Harness({ onSubmit }: { onSubmit: () => void }) {
  const [opener, setOpener] = useState<HTMLElement | null>(null);
  return (
    <main>
      <h1 tabIndex={-1}>Page</h1>
      {/* WebKit: a mouse click does not focus the button — simulated by blurring it before the dialog opens */}
      <button type="button" onMouseDown={(e) => e.preventDefault()} onClick={(e) => setOpener(e.currentTarget)}>Open</button>
      {opener ? (
        <Dialog title="Delete?" submitLabel="Delete" danger opener={opener} onSubmit={onSubmit} onClose={() => setOpener(null)}>
          <p>Item</p>
        </Dialog>
      ) : null}
    </main>
  );
}

describe('shared Dialog (T-06 Q12)', () => {
  beforeAll(() => initI18n('en'));

  it('TC024_no_field_focuses_the_primary_button_so_enter_confirms', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    render(<Harness onSubmit={onSubmit} />);
    await user.click(screen.getByRole('button', { name: 'Open' }));
    expect(screen.getByRole('button', { name: 'Delete' })).toHaveFocus();
    await user.keyboard('{Enter}');
    expect(onSubmit).toHaveBeenCalledOnce();
  });

  it('TC022_focus_returns_to_the_given_opener_even_if_the_click_did_not_focus_it', async () => {
    const user = userEvent.setup();
    render(<Harness onSubmit={() => undefined} />);
    const open = screen.getByRole('button', { name: 'Open' });
    await user.click(open);
    expect(open).not.toHaveFocus();
    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await waitFor(() => expect(open).toHaveFocus());
  });
});

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../app/tokens.dart';
import '../../core/api_client.dart';
import '../../core/async_view.dart';
import '../../core/format.dart';
import '../../shared/shared.dart';
import 'exhibition_widgets.dart';
import 'exhibitions.dart';

/// One open invitation in the student's list (BR-51).
class InvitationCard extends StatelessWidget {
  const InvitationCard({super.key, required this.invitation});

  final Invitation invitation;

  @override
  Widget build(BuildContext context) {
    final i = invitation;
    return Card(
      child: ListTile(
        leading: const Icon(Icons.mail_outline),
        title: Text('Invitation: ${i.exhibitionName}'),
        subtitle: Text('${i.title}\nAnswer by ${formatDate(i.respondBy)}'),
        isThreeLine: true,
        trailing: const Icon(Icons.chevron_right),
        onTap: () => context.push('/student/invitations/${i.id}'),
      ),
    );
  }
}

/// An invitation for the student: agree with a price or decline while it is open (BR-51).
class InvitationDetailScreen extends ConsumerWidget {
  const InvitationDetailScreen({super.key, required this.id});

  final int id;

  @override
  Widget build(BuildContext context, WidgetRef ref) => Scaffold(
        appBar: AppBar(leading: const AppBackButton(), leadingWidth: 48, titleSpacing: 0, title: const Text('Invitation')),
        body: AsyncValueView(
          value: ref.watch(myInvitationProvider(id)),
          onRetry: () => ref.invalidate(myInvitationProvider(id)),
          data: (i) => _InvitationBody(key: ValueKey('${i.id}-${i.state}'), invitation: i),
        ),
      );
}

class _InvitationBody extends ConsumerStatefulWidget {
  const _InvitationBody({super.key, required this.invitation});

  final Invitation invitation;

  @override
  ConsumerState<_InvitationBody> createState() => _InvitationBodyState();
}

class _InvitationBodyState extends ConsumerState<_InvitationBody> {
  final _price = TextEditingController();
  bool _notForSale = false;
  final _reason = TextEditingController();
  bool _busy = false;

  @override
  void dispose() {
    _price.dispose();
    _reason.dispose();
    super.dispose();
  }

  void _toast(String text) => ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(text)));

  Future<void> _run(Future<void> Function() action) async {
    setState(() => _busy = true);
    try {
      await action();
    } catch (e) {
      if (!mounted) return;
      _toast(ApiException.from(e).message);
      setState(() => _busy = false);
      // Answered on the website, withdrawn or no longer possible meanwhile: show it as it is now
      ref.invalidate(myInvitationProvider(widget.invitation.id));
    }
  }

  Future<void> _accept() async {
    final error = _notForSale ? null : validatePrice(_price.text, label: 'an asking price');
    if (error != null) return _toast(error);
    final container = ProviderScope.containerOf(context);
    await _run(() async {
      final entryId = await ref.read(exhibitionRepositoryProvider).acceptInvitation(widget.invitation.id, parseMoney(_price.text), notForSale: _notForSale);
      if (!mounted) return;
      _toast('Thank you! Your painting is now in the exhibition.');
      context.pushReplacement('/student/exhibition-entries/$entryId');
      refreshExhibitionData(container);
    });
  }

  Future<void> _decline() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (context) => ArtDialog(
        title: const Text('Decline this invitation?'),
        content: TextField(
          controller: _reason,
          maxLength: 300,
          decoration: const InputDecoration(labelText: 'Reason (optional)'),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('CANCEL')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('DECLINE')),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    final container = ProviderScope.containerOf(context);
    await _run(() async {
      await ref.read(exhibitionRepositoryProvider).declineInvitation(widget.invitation.id, _reason.text.trim());
      if (!mounted) return;
      _toast('You declined the invitation.');
      refreshExhibitionData(container);
    });
  }

  @override
  Widget build(BuildContext context) {
    final i = widget.invitation;
    final text = Theme.of(context).textTheme;
    return ListView(
      padding: readingPadding(context, top: AppSpacing.gutter, bottom: AppSpacing.gutter),
      children: [
        Center(
          child: SizedBox(
            width: 220,
            child: ArtworkFrame(
              aspectRatio: 1,
              child: i.hasThumbnail
                  ? AuthImage(submissionId: i.submissionId, semanticLabel: i.title)
                  : const ImagePlaceholder(),
            ),
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(i.title, style: text.headlineSmall!.copyWith(fontStyle: FontStyle.italic)),
        Text(i.competitionTitle, style: text.bodySmall),
        const SizedBox(height: AppSpacing.md),
        InfoRow('Exhibition', i.exhibitionName),
        InfoRow('Venue', '${i.venue}, ${i.city}'),
        InfoRow('Dates', dateRange(i.startDate, i.endDate)),
        InfoRow('Answer by', formatDate(i.respondBy)),
        InfoRow('Status', i.state.label),
        if (i.message != null) InfoRow('Message', i.message!),
        if (i.declineReason != null) InfoRow('Your reason', i.declineReason!),
        const SizedBox(height: AppSpacing.md),
        if (i.isOpen) ...[
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            value: _notForSale,
            onChanged: (v) => setState(() => _notForSale = v),
            title: const Text('Show it only, not for sale'),
            subtitle: const Text('Lend the painting for the exhibition only: no price is needed and it cannot be sold.'),
          ),
          if (!_notForSale) MoneyField(controller: _price, label: 'Your asking price'),
          const SizedBox(height: AppSpacing.xs),
          Text(
            'You decide the price and receive the whole sale price. The painting is in the exhibition as soon as you agree.',
            style: text.bodySmall,
          ),
          const SizedBox(height: AppSpacing.md),
          FilledButton.icon(
            onPressed: _busy ? null : _accept,
            icon: const Icon(Icons.check),
            label: const Text('Agree'),
          ),
          const SizedBox(height: AppSpacing.sm),
          TextButton(
            onPressed: _busy ? null : _decline,
            style: TextButton.styleFrom(foregroundColor: AppColors.danger),
            child: const Text('Decline'),
          ),
        ] else if (i.entryId != null)
          OutlinedButton(
            onPressed: () => context.push('/student/exhibition-entries/${i.entryId}'),
            child: const Text('See the exhibition entry'),
          ),
      ],
    );
  }
}

/// Invitations of an exhibition on the staff page; open ones can be withdrawn (BR-51).
class ExhibitionInvitations extends ConsumerWidget {
  const ExhibitionInvitations({super.key, required this.exhibitionId, required this.onWithdraw});

  final int exhibitionId;
  final void Function(Invitation invitation) onWithdraw;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final items = ref.watch(exhibitionInvitationsProvider(exhibitionId)).value ?? const <Invitation>[];
    if (items.isEmpty) return const SizedBox.shrink();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader('Invitations', padding: EdgeInsets.fromLTRB(0, AppSpacing.lg, 0, AppSpacing.sm)),
        for (final i in items)
          ListTile(
            contentPadding: EdgeInsets.zero,
            title: Text(i.title, style: const TextStyle(fontStyle: FontStyle.italic)),
            subtitle: Text([
              '${i.studentName} (${i.studentCode})',
              if (i.isOpen) 'Waiting for an answer by ${formatDate(i.respondBy)}' else i.state.label,
              if (i.askingPrice != null) formatMoney(i.askingPrice!),
              if (i.declineReason != null) i.declineReason!,
            ].join(' · ')),
            trailing: i.isOpen ? TextButton(onPressed: () => onWithdraw(i), child: const Text('Withdraw')) : null,
          ),
      ],
    );
  }
}

/// Staff choose paintings, write a message and the last day to answer (BR-51).
class InviteScreen extends ConsumerWidget {
  const InviteScreen({super.key, required this.exhibitionId});

  final int exhibitionId;

  @override
  Widget build(BuildContext context, WidgetRef ref) => Scaffold(
        appBar: AppBar(leading: const AppBackButton(), leadingWidth: 48, titleSpacing: 0, title: const Text('Invite students')),
        body: AsyncValueView(
          value: ref.watch(staffExhibitionProvider(exhibitionId)),
          onRetry: () => ref.invalidate(staffExhibitionProvider(exhibitionId)),
          data: (e) => _InviteForm(exhibition: e),
        ),
      );
}

class _InviteForm extends ConsumerStatefulWidget {
  const _InviteForm({required this.exhibition});

  final ExhibitionDetail exhibition;

  @override
  ConsumerState<_InviteForm> createState() => _InviteFormState();
}

class _InviteFormState extends ConsumerState<_InviteForm> {
  final _search = TextEditingController();
  final _message = TextEditingController();
  final _chosen = <int>{};
  late Future<List<EligibleSubmission>> _candidates = _load('');
  late DateTime _respondBy = _defaultDay();
  bool _busy = false;

  // The last day before the exhibition starts (never before today)
  DateTime get _last {
    final s = widget.exhibition.startDate;
    final day = DateTime(s.year, s.month, s.day - 1);
    return day.isBefore(todayDate()) ? todayDate() : day;
  }

  DateTime _defaultDay() {
    final t = todayDate();
    final week = DateTime(t.year, t.month, t.day + 7);
    return week.isBefore(_last) ? week : _last;
  }

  Future<List<EligibleSubmission>> _load(String q) =>
      ref.read(exhibitionRepositoryProvider).invitationCandidates(widget.exhibition.id, q);

  @override
  void dispose() {
    _search.dispose();
    _message.dispose();
    super.dispose();
  }

  void _toast(String text) => ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(text)));

  Future<void> _send() async {
    if (_chosen.isEmpty) return _toast('Please choose at least one painting');
    final container = ProviderScope.containerOf(context);
    setState(() => _busy = true);
    try {
      final count = await ref.read(exhibitionRepositoryProvider).invite(widget.exhibition.id,
          submissionIds: _chosen.toList(), message: _message.text.trim(), respondBy: _respondBy);
      if (!mounted) return;
      _toast(count == 1 ? '1 invitation sent.' : '$count invitations sent.');
      context.pop();
      refreshExhibitionData(container);
    } catch (e) {
      if (!mounted) return;
      _toast(ApiException.from(e).message);
      setState(() {
        _busy = false;
        // Some may have been invited or sold meanwhile
        _candidates = _load(_search.text);
        _chosen.clear();
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: readingPadding(context, top: AppSpacing.gutter, bottom: AppSpacing.gutter),
      children: [
        Text(widget.exhibition.name, style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: AppSpacing.sm),
        TextField(
          controller: _search,
          decoration: const InputDecoration(hintText: 'Search by painting, student or competition', prefixIcon: Icon(Icons.search)),
          onSubmitted: (v) => setState(() => _candidates = _load(v)),
        ),
        const SizedBox(height: AppSpacing.sm),
        FutureBuilder<List<EligibleSubmission>>(
          future: _candidates,
          builder: (context, snap) {
            if (snap.hasError) return Text(ApiException.from(snap.error!).message);
            if (!snap.hasData || snap.connectionState != ConnectionState.done) {
              return const Padding(padding: EdgeInsets.all(AppSpacing.md), child: Center(child: CircularProgressIndicator()));
            }
            final items = snap.data!;
            if (items.isEmpty) return const NoticeCard(text: 'No painting that can be invited was found.');
            return Column(children: [
              for (final s in items)
                CheckboxListTile(
                  contentPadding: EdgeInsets.zero,
                  value: _chosen.contains(s.id),
                  onChanged: (v) => setState(() => v == true ? _chosen.add(s.id) : _chosen.remove(s.id)),
                  title: Text(s.title, style: const TextStyle(fontStyle: FontStyle.italic)),
                  subtitle: Text('${s.studentName} (${s.studentCode}) · ${s.competitionTitle}'),
                  secondary: SizedBox(
                    width: 56,
                    height: 56,
                    child: ArtworkFrame(
                      aspectRatio: null,
                      matWidth: 3,
                      child: s.hasThumbnail ? AuthImage(submissionId: s.id, semanticLabel: s.title) : const ImagePlaceholder(),
                    ),
                  ),
                ),
            ]);
          },
        ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: _message,
          maxLength: 500,
          maxLines: 3,
          decoration: const InputDecoration(labelText: 'Message to the students (optional)'),
        ),
        const SizedBox(height: AppSpacing.sm),
        DateField(
          label: 'Answer by *',
          value: _respondBy,
          firstDate: todayDate(),
          lastDate: _last,
          onChanged: (d) => setState(() => _respondBy = d),
        ),
        const SizedBox(height: AppSpacing.md),
        FilledButton.icon(
          onPressed: _busy ? null : _send,
          icon: const Icon(Icons.send_outlined),
          label: Text(_chosen.isEmpty ? 'Send invitations' : 'Send ${_chosen.length} invitation${_chosen.length == 1 ? '' : 's'}'),
        ),
      ],
    );
  }
}

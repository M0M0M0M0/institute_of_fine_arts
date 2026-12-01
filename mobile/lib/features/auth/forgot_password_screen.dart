import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../app/tokens.dart';
import '../../core/api_client.dart';
import '../../shared/shared.dart';
import 'auth.dart';

/// Asks for a password reset link (F-M16-01). The link in the e-mail opens the website, where the new password is set.
class ForgotPasswordScreen extends ConsumerStatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  ConsumerState<ForgotPasswordScreen> createState() => _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends ConsumerState<ForgotPasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  final _user = TextEditingController();
  bool _busy = false;
  String? _error;

  /// The answer of the server once the request was sent.
  String? _sent;

  @override
  void dispose() {
    _user.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final message = await ref.read(authRepositoryProvider).forgotPassword(_user.text.trim());
      if (mounted) setState(() => _sent = message);
    } catch (e) {
      if (mounted) setState(() => _error = ApiException.from(e).message);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final sent = _sent;
    return Scaffold(
      appBar: AppBar(leading: const AppBackButton(), leadingWidth: 48, titleSpacing: 0, title: const Text('Forgot password')),
      body: ListView(
        padding: readingPadding(context, top: AppSpacing.gutter, bottom: AppSpacing.gutter),
        children: [
          if (sent != null) ...[
            const Icon(Icons.mark_email_read_outlined, size: 40, color: AppColors.brassText),
            const SizedBox(height: AppSpacing.md),
            Semantics(liveRegion: true, child: Text(sent, style: text.bodyLarge, textAlign: TextAlign.center)),
            const SizedBox(height: AppSpacing.sm),
            Text(
              'Open the link in the e-mail to set a new password on the website, then sign in here.',
              style: text.bodyMedium!.copyWith(color: AppColors.muted),
              textAlign: TextAlign.center,
            ),
          ] else
            Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text('Enter your username or e-mail. We send you a link to set a new password.', style: text.bodyMedium),
                  const SizedBox(height: AppSpacing.lg),
                  TextFormField(
                    controller: _user,
                    enabled: !_busy,
                    maxLength: 100,
                    autofillHints: const [AutofillHints.username, AutofillHints.email],
                    keyboardType: TextInputType.emailAddress,
                    decoration: InputDecoration(labelText: 'Username or e-mail', counterText: '', errorText: _error, errorMaxLines: 3),
                    onFieldSubmitted: (_) => _submit(),
                    validator: (v) => (v == null || v.trim().isEmpty) ? 'Enter your username or e-mail' : null,
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  FilledButton(
                    onPressed: _busy ? null : _submit,
                    child: Text(_busy ? 'SENDING…' : 'SEND THE LINK'),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

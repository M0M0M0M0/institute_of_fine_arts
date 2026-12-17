import 'package:flutter/material.dart';

import '../../app/tokens.dart';
import '../../shared/shared.dart';

/// Privacy policy of the app (`/privacy`, open to everyone): what personal data is kept, who sees it, and which phone
/// permissions the app uses. Static text; the same policy as the website's /privacy page (keep the two in step).
class PrivacyScreen extends StatelessWidget {
  const PrivacyScreen({super.key});

  static const _sections = <(String, String)>[
    (
      'What we keep',
      'Students, teachers and staff: name, e-mail, phone, date of birth, address, and study or work details, entered '
          'by the administrator. Competition entries: your pictures, texts, the jury\'s scores and comments, and '
          'awards. Buyers at exhibitions: name, phone, e-mail and address, recorded by the staff when a painting is '
          'sold. Activity log: who signed in or changed something, and when.',
    ),
    (
      'What is public',
      'Only the painting, its title, the student\'s name and the award of entries rated BEST or awarded in a '
          'competition whose results are published. Scores are never public.',
    ),
    (
      'Phone permissions',
      'The app asks for one permission: notifications. It first explains what they are for, and you may say no or '
          'turn them off at any time in the phone settings. To add a picture the app opens the phone\'s own camera '
          'app or picture chooser, so it needs no camera or storage permission and only receives the pictures you '
          'choose.',
    ),
    (
      'Notifications',
      'Notifications tell you about competitions, grades, results, awards, exhibitions and sales. Push '
          'notifications are delivered through Google Firebase; the app sends Firebase only this phone\'s '
          'notification token, which is removed when you sign out.',
    ),
    (
      'How it is protected',
      'Passwords are stored only as BCrypt hashes. The sign-in token is kept in the phone\'s secure storage. Every '
          'screen and picture checks who may see it, and a locked account or a changed password ends every open '
          'session.',
    ),
    (
      'How long we keep it',
      'Accounts are kept while the person studies or works at the institute; an account with entries, grades or '
          'sales is locked instead of deleted, so results and payments stay correct.',
    ),
    ('Your rights', 'You may ask to see or correct your data through the contact page of the institute\'s website.'),
  ];

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return Scaffold(
      appBar: AppBar(leading: const AppBackButton(), leadingWidth: 48, titleSpacing: 0, title: const Text('Privacy')),
      body: ListView(
        padding: readingPadding(context, top: AppSpacing.gutter, bottom: AppSpacing.gutter),
        children: [
          Semantics(header: true, child: Text('Privacy policy', style: text.headlineMedium)),
          const SizedBox(height: AppSpacing.sm),
          Text(
            'What personal information the Institute of Fine Arts keeps in this app and on its website, and how it is '
            'used.',
            style: text.bodyLarge!.copyWith(color: AppColors.muted),
          ),
          for (final (title, body) in _sections) ...[
            const SizedBox(height: AppSpacing.lg),
            Semantics(header: true, child: Text(title, style: text.titleMedium)),
            const SizedBox(height: AppSpacing.xs),
            Text(body, style: text.bodyMedium),
          ],
        ],
      ),
    );
  }
}

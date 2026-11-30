import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../app/tokens.dart';
import '../../core/format.dart';
import 'awarding.dart';

/// Label "Result adjusted on …" for staff and students.
class AdjustedLabel extends StatelessWidget {
  const AdjustedLabel(this.adjustedAt, {super.key});

  final DateTime adjustedAt;

  @override
  Widget build(BuildContext context) {
    const color = AppColors.brassText;
    return Container(
      margin: const EdgeInsets.symmetric(vertical: 4),
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
      decoration: BoxDecoration(color: color.withValues(alpha: 0.12), borderRadius: BorderRadius.circular(8)),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.edit_note, size: 18, color: color),
          const SizedBox(width: 6),
          Flexible(
            child: Text('Result adjusted on ${formatDate(adjustedAt)}',
                style: TextStyle(color: color, fontWeight: FontWeight.w600)),
          ),
        ],
      ),
    );
  }
}

/// Asks the API whether the published results were adjusted; shows the label only then.
/// Nothing is shown while loading or on an error (it is extra information).
class AdjustedBadge extends ConsumerWidget {
  const AdjustedBadge({super.key, required this.competitionId});

  final int competitionId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final adjusted = ref.watch(resultAdjustedAtProvider(competitionId));
    return switch (adjusted) {
      AsyncData(:final value) when value != null => Align(alignment: Alignment.centerLeft, child: AdjustedLabel(value)),
      _ => const SizedBox.shrink(),
    };
  }
}

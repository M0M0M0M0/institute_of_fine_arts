import 'package:flutter/material.dart';
import 'package:flutter_widget_from_html_core/flutter_widget_from_html_core.dart';

import '../core/rich_text.dart';
import 'api_urls.dart';
import 'public_image.dart';

/// Shows a description written with the rich text editor (HTML) or before it existed (plain text).
///
/// The HTML is only drawn, never run: no scripts, no styles from the text, and no pictures but those the staff uploaded
/// for a description (`/files/content/…`). Only the tags the editor
/// and TinyMCE produce (paragraphs, headings, bold, italic, underline, strike, lists, quotes, links, tables) have an
/// effect. Used for entry descriptions and a competition's Description / Rules (sanitized by the server, BR-50).
class RichTextView extends StatelessWidget {
  const RichTextView(this.stored, {super.key, this.style});

  final String stored;
  final TextStyle? style;

  @override
  Widget build(BuildContext context) {
    final textStyle = style ?? Theme.of(context).textTheme.bodyMedium;
    if (!looksLikeHtml(stored)) return Text(stored, style: textStyle);
    return HtmlWidget(
      stored,
      textStyle: textStyle,
      // The renderer would load a picture from any `<img src="...">`; only the institute's own pictures are drawn,
      // never one from anywhere else on the internet
      customWidgetBuilder: (element) => switch (element.localName) {
        'img' when isContentImage(element.attributes['src']) => ContentImage(
          src: element.attributes['src']!,
          alt: element.attributes['alt'],
          width: double.tryParse(element.attributes['width'] ?? ''),
        ),
        'img' ||
        'video' ||
        'audio' ||
        'iframe' ||
        'object' ||
        'embed' => const SizedBox.shrink(),
        _ => null,
      },
      // Paragraphs close together, like in the editor
      customStylesBuilder: (element) => switch (element.localName) {
        'p' => {'margin': '0 0 0.6em 0'},
        'ul' || 'ol' || 'blockquote' || 'table' => {'margin': '0 0 0.6em 0'},
        // Headings inside a text: a little larger than the text, not page titles
        'h2' => {'font-size': '1.25em', 'font-weight': '600', 'margin': '0.8em 0 0.3em 0'},
        'h3' => {'font-size': '1.12em', 'font-weight': '600', 'margin': '0.8em 0 0.3em 0'},
        'h4' => {'font-size': '1em', 'font-weight': '600', 'margin': '0.8em 0 0.3em 0'},
        'td' || 'th' => {'border': '1px solid #c9d3d6', 'padding': '4px 8px'},
        _ => null,
      },
    );
  }
}

/// A picture of a description (e.g. a sponsor's logo): at most as wide as the text.
class ContentImage extends StatelessWidget {
  const ContentImage({super.key, required this.src, this.alt, this.width});

  final String src;
  final String? alt;
  final double? width;

  @override
  Widget build(BuildContext context) {
    final label = alt?.trim() ?? '';
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Align(
        alignment: Alignment.centerLeft,
        child: SizedBox(
          width: width,
          child: PublicImage(
            url: ApiUrls.contentImage(src),
            fit: BoxFit.contain,
            semanticLabel: label.isEmpty ? null : label,
          ),
        ),
      ),
    );
  }
}
